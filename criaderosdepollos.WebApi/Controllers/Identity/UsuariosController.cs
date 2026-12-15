using CriaderosDePollos.Application.Dtos.Identity.Usuarios;
using CriaderosDePollos.WebApi.Configurations;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RolIdentity = CriaderosDePollos.Entities.MicrosoftIdentity.Role;
using UsuarioIdentity = CriaderosDePollos.Entities.MicrosoftIdentity.User;


namespace CriaderosDePollos.WebApi.Controllers.Identity
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesDelSistema.Admin)]
    public class UsuariosController : ControllerBase
    {
        private readonly UserManager<UsuarioIdentity> _userManager;
        private readonly RoleManager<RolIdentity> _roleManager;

        public UsuariosController(UserManager<UsuarioIdentity> userManager, RoleManager<RolIdentity> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        [HttpGet("All")]
        public async Task<ActionResult<List<UsuarioResponseDto>>> ObtenerTodos()
        {
            var usuarios = await _userManager.Users.OrderBy(u => u.Email).ToListAsync();
            var resultado = new List<UsuarioResponseDto>();
            foreach (var usuario in usuarios)
            {
                resultado.Add(await AResponseAsync(usuario));
            }
            return Ok(resultado);
        }

        [HttpGet("ById")]
        public async Task<ActionResult<UsuarioResponseDto>> ObtenerPorId([FromQuery] Guid id)
        {
            var usuario = await _userManager.FindByIdAsync(id.ToString());
            if (usuario is null) return NoEncontrado();
            return Ok(await AResponseAsync(usuario));
        }

        [HttpPost("Registrar")]
        public async Task<IActionResult> Registrar([FromBody] UsuarioCrearRequestDto dto)
        {
            var (roles, errorRoles) = await ResolverRolesAsync(dto.Roles);
            if (errorRoles is not null) return Rechazar(errorRoles);

            if (await _userManager.FindByEmailAsync(dto.Email) is not null)
                return Rechazar($"Ya existe un usuario con el email '{dto.Email}'.");

            var usuario = new UsuarioIdentity
            {
                UserName = dto.Email,
                Email = dto.Email,
                Nombres = dto.Nombres.Trim(),
                Apellidos = dto.Apellidos.Trim(),
                FechaNacimiento = dto.FechaNacimiento
            };

            var creado = await _userManager.CreateAsync(usuario, dto.Password);
            if (!creado.Succeeded) return Rechazar(Describir(creado));

            if (roles.Count > 0)
            {
                var asignado = await _userManager.AddToRolesAsync(usuario, roles);
                if (!asignado.Succeeded)
                {
                    await _userManager.DeleteAsync(usuario);
                    return Rechazar(Describir(asignado));
                }
            }

            return Ok(await AResponseAsync(usuario));
        }

        [HttpPut("Editar")]
        public async Task<IActionResult> Editar([FromQuery] Guid id, [FromBody] UsuarioEditarRequestDto dto)
        {
            var usuario = await _userManager.FindByIdAsync(id.ToString());
            if (usuario is null) return NoEncontrado();

            var (rolesNuevos, errorRoles) = await ResolverRolesAsync(dto.Roles);
            if (errorRoles is not null) return Rechazar(errorRoles);

            var otro = await _userManager.FindByEmailAsync(dto.Email);
            if (otro is not null && otro.Id != usuario.Id)
                return Rechazar($"Ya existe otro usuario con el email '{dto.Email}'.");

            var rolesActuales = await _userManager.GetRolesAsync(usuario);
            var quitaAdmin = Contiene(rolesActuales, RolesDelSistema.Admin) && !Contiene(rolesNuevos, RolesDelSistema.Admin);
            if (quitaAdmin)
            {
                if (EsUsuarioActual(usuario))
                    return Conflicto("No podés quitarte a vos mismo el rol Admin.");
                if (await EsUltimoAdminAsync())
                    return Conflicto("No se puede quitar el rol Admin al único administrador del sistema.");
            }

            var usabaEmailComoUserName = string.Equals(usuario.UserName, usuario.Email, StringComparison.OrdinalIgnoreCase);
            usuario.Nombres = dto.Nombres.Trim();
            usuario.Apellidos = dto.Apellidos.Trim();
            usuario.FechaNacimiento = dto.FechaNacimiento;

            if (!string.Equals(usuario.Email, dto.Email, StringComparison.OrdinalIgnoreCase))
            {
                var email = await _userManager.SetEmailAsync(usuario, dto.Email);
                if (!email.Succeeded) return Rechazar(Describir(email));
                if (usabaEmailComoUserName)
                {
                    var userName = await _userManager.SetUserNameAsync(usuario, dto.Email);
                    if (!userName.Succeeded) return Rechazar(Describir(userName));
                }
            }
            else
            {
                var actualizado = await _userManager.UpdateAsync(usuario);
                if (!actualizado.Succeeded) return Rechazar(Describir(actualizado));
            }

            if (!string.IsNullOrWhiteSpace(dto.NuevaPassword))
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(usuario);
                var cambio = await _userManager.ResetPasswordAsync(usuario, token, dto.NuevaPassword);
                if (!cambio.Succeeded) return Rechazar(Describir(cambio));
            }

            var aQuitar = rolesActuales.Where(r => !Contiene(rolesNuevos, r)).ToList();
            var aAgregar = rolesNuevos.Where(r => !Contiene(rolesActuales, r)).ToList();
            if (aQuitar.Count > 0)
            {
                var quitado = await _userManager.RemoveFromRolesAsync(usuario, aQuitar);
                if (!quitado.Succeeded) return Rechazar(Describir(quitado));
            }
            if (aAgregar.Count > 0)
            {
                var agregado = await _userManager.AddToRolesAsync(usuario, aAgregar);
                if (!agregado.Succeeded) return Rechazar(Describir(agregado));
            }

            return Ok(await AResponseAsync(usuario));
        }

        [HttpDelete("Eliminar")]
        public async Task<IActionResult> Eliminar([FromQuery] Guid id)
        {
            var usuario = await _userManager.FindByIdAsync(id.ToString());
            if (usuario is null) return NoEncontrado();

            if (EsUsuarioActual(usuario))
                return Conflicto("No podés eliminar tu propio usuario.");

            if (await _userManager.IsInRoleAsync(usuario, RolesDelSistema.Admin) && await EsUltimoAdminAsync())
                return Conflicto("No se puede eliminar al único administrador del sistema.");

            var eliminado = await _userManager.DeleteAsync(usuario);
            if (!eliminado.Succeeded) return Rechazar(Describir(eliminado));
            return NoContent();
        }

        private async Task<UsuarioResponseDto> AResponseAsync(UsuarioIdentity usuario)
        {
            var roles = await _userManager.GetRolesAsync(usuario);
            return new UsuarioResponseDto
            {
                Id = usuario.Id,
                UserName = usuario.UserName ?? string.Empty,
                Email = usuario.Email ?? string.Empty,
                Nombres = usuario.Nombres,
                Apellidos = usuario.Apellidos,
                FechaNacimiento = usuario.FechaNacimiento,
                Roles = roles.OrderBy(r => r).ToList()
            };
        }

        private async Task<(List<string> Roles, string? Error)> ResolverRolesAsync(IEnumerable<string>? pedidos)
        {
            var resultado = new List<string>();
            foreach (var nombre in (pedidos ?? Enumerable.Empty<string>()).Where(n => !string.IsNullOrWhiteSpace(n)))
            {
                var rol = await _roleManager.FindByNameAsync(nombre.Trim());
                if (rol?.Name is null) return (resultado, $"El rol '{nombre}' no existe.");
                if (!Contiene(resultado, rol.Name)) resultado.Add(rol.Name);
            }
            return (resultado, null);
        }

        private async Task<bool> EsUltimoAdminAsync()
        {
            var admins = await _userManager.GetUsersInRoleAsync(RolesDelSistema.Admin);
            return admins.Count <= 1;
        }

        private bool EsUsuarioActual(UsuarioIdentity usuario)
        {
            var idActual = this.User.FindFirst("Id")?.Value;
            return string.Equals(idActual, usuario.Id.ToString(), StringComparison.OrdinalIgnoreCase);
        }

        private static bool Contiene(IEnumerable<string> roles, string rol) =>
            roles.Any(r => string.Equals(r, rol, StringComparison.OrdinalIgnoreCase));

        private static string Describir(IdentityResult resultado) =>
            string.Join(" ", resultado.Errors.Select(e => e.Description));

        private ObjectResult Rechazar(string mensaje) =>
            Problem(detail: mensaje, statusCode: StatusCodes.Status400BadRequest);

        private ObjectResult Conflicto(string mensaje) =>
            Problem(detail: mensaje, statusCode: StatusCodes.Status409Conflict);

        private ObjectResult NoEncontrado() =>
            Problem(detail: "El usuario no existe.", statusCode: StatusCodes.Status404NotFound);
    }
}
