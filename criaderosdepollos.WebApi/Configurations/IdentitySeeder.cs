using Microsoft.AspNetCore.Identity;
using RolIdentity = CriaderosDePollos.Entities.MicrosoftIdentity.Role;
using UsuarioIdentity = CriaderosDePollos.Entities.MicrosoftIdentity.User;


namespace CriaderosDePollos.WebApi.Configurations
{
    public static class IdentitySeeder
    {
        public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
        {
            var roleManager = services.GetRequiredService<RoleManager<RolIdentity>>();
            var userManager = services.GetRequiredService<UserManager<UsuarioIdentity>>();

            foreach (var nombre in RolesDelSistema.Todos)
            {
                if (!await roleManager.RoleExistsAsync(nombre))
                {
                    var creado = await roleManager.CreateAsync(new RolIdentity { Name = nombre });
                    if (!creado.Succeeded)
                    {
                        logger.LogError("No se pudo crear el rol {Rol}: {Errores}", nombre,
                            string.Join(" ", creado.Errors.Select(e => e.Description)));
                    }
                }
            }

            var email = configuration["SeedAdmin:Email"];
            var password = configuration["SeedAdmin:Password"];
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                return;
            }

            var admin = await userManager.FindByEmailAsync(email);
            if (admin is null)
            {
                admin = new UsuarioIdentity
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    Nombres = "Administrador",
                    Apellidos = "del Sistema"
                };
                var creado = await userManager.CreateAsync(admin, password);
                if (!creado.Succeeded)
                {
                    logger.LogError("No se pudo crear el administrador inicial: {Errores}",
                        string.Join(" ", creado.Errors.Select(e => e.Description)));
                    return;
                }
            }

            if (!await userManager.IsInRoleAsync(admin, RolesDelSistema.Admin))
            {
                await userManager.AddToRoleAsync(admin, RolesDelSistema.Admin);
            }
        }
    }
}
