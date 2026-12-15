using CriaderosDePollos.Application.Dtos.Identity.Roles;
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
    public class RolesController : ControllerBase
    {
        private readonly RoleManager<RolIdentity> _roleManager;
        private readonly UserManager<UsuarioIdentity> _userManager;

        public RolesController(RoleManager<RolIdentity> roleManager, UserManager<UsuarioIdentity> userManager)
        {
            _roleManager = roleManager;
            _userManager = userManager;
        }

        [HttpGet("All")]
        public async Task<ActionResult<List<RolResponseDto>>> ObtenerTodos()
        {
            var roles = await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();
            var resultado = new List<RolResponseDto>();
            foreach (var rol in roles)
            {
                resultado.Add(await AResponseAsync(rol));
            }
            return Ok(resultado);
        }

        [HttpGet("ById")]
        public async Task<ActionResult<RolResponseDto>> ObtenerPorId([FromQuery] Guid id)
        {
            var rol = await _roleManager.FindByIdAsync(id.ToString());
            if (rol is null) return NoEncontrado();
            return Ok(await AResponseAsync(rol));
        }

        [HttpPost("Registrar")]
        public async Task<IActionResult> Registrar([FromBody] RolRequestDto dto)
        {
            var rol = new RolIdentity { Name = dto.Nombre.Trim() };
            var creado = await _roleManager.CreateAsync(rol);
            if (!creado.Succeeded) return Rechazar(Describir(creado));
            return Ok(await AResponseAsync(rol));
        }

        [HttpPut("Editar")]
        public async Task<IActionResult> Editar([FromQuery] Guid id, [FromBody] RolRequestDto dto)
        {
            var rol = await _roleManager.FindByIdAsync(id.ToString());
            if (rol is null) return NoEncontrado();

            if (RolesDelSistema.EsProtegido(rol.Name))
                return Conflicto($"El rol '{rol.Name}' es del sistema y no se puede modificar.");

            rol.Name = dto.Nombre.Trim();
            var actualizado = await _roleManager.UpdateAsync(rol);
            if (!actualizado.Succeeded) return Rechazar(Describir(actualizado));
            return Ok(await AResponseAsync(rol));
        }

        [HttpDelete("Eliminar")]
        public async Task<IActionResult> Eliminar([FromQuery] Guid id)
        {
            var rol = await _roleManager.FindByIdAsync(id.ToString());
            if (rol is null) return NoEncontrado();

            if (RolesDelSistema.EsProtegido(rol.Name))
                return Conflicto($"El rol '{rol.Name}' es del sistema y no se puede eliminar.");

            var usuarios = (await _userManager.GetUsersInRoleAsync(rol.Name!)).Count;
            if (usuarios > 0)
                return Conflicto($"No se puede eliminar el rol porque tiene {usuarios} usuario(s) asignado(s). Quitalo de esos usuarios primero.");

            var eliminado = await _roleManager.DeleteAsync(rol);
            if (!eliminado.Succeeded) return Rechazar(Describir(eliminado));
            return NoContent();
        }

        private async Task<RolResponseDto> AResponseAsync(RolIdentity rol)
        {
            var cantidad = string.IsNullOrEmpty(rol.Name) ? 0 : (await _userManager.GetUsersInRoleAsync(rol.Name)).Count;
            return new RolResponseDto { Id = rol.Id, Nombre = rol.Name ?? string.Empty, CantidadUsuarios = cantidad };
        }

        private static string Describir(IdentityResult resultado) =>
            string.Join(" ", resultado.Errors.Select(e => e.Description));

        private ObjectResult Rechazar(string mensaje) =>
            Problem(detail: mensaje, statusCode: StatusCodes.Status400BadRequest);

        private ObjectResult Conflicto(string mensaje) =>
            Problem(detail: mensaje, statusCode: StatusCodes.Status409Conflict);

        private ObjectResult NoEncontrado() =>
            Problem(detail: "El rol no existe.", statusCode: StatusCodes.Status404NotFound);
    }
}
