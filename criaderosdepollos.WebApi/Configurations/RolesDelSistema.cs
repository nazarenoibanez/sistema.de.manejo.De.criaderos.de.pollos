namespace CriaderosDePollos.WebApi.Configurations
{
  
        public static class RolesDelSistema
        {
            public const string Admin = "Admin";
            public const string Usuario = "Usuario";

            public static readonly string[] Todos = { Admin, Usuario };

            public static bool EsProtegido(string? nombre) =>
                string.Equals(nombre, Admin, StringComparison.OrdinalIgnoreCase);
        }
    
}
