using Microsoft.AspNetCore.Identity;

namespace CriaderosDePollos.WebApi.Configurations
{
    public class DescriptorDeErrores : IdentityErrorDescriber
    {
        private static IdentityError Error(string codigo, string descripcion) =>
           new() { Code = codigo, Description = descripcion };

        public override IdentityError DefaultError() =>
            Error(nameof(DefaultError), "Ocurrió un error desconocido.");

        public override IdentityError ConcurrencyFailure() =>
            Error(nameof(ConcurrencyFailure), "El registro fue modificado por otra persona. Volvé a cargarlo e intentá de nuevo.");

        public override IdentityError PasswordMismatch() =>
            Error(nameof(PasswordMismatch), "La contraseña actual es incorrecta.");

        public override IdentityError InvalidToken() =>
            Error(nameof(InvalidToken), "El token no es válido.");

        public override IdentityError InvalidUserName(string? userName) =>
            Error(nameof(InvalidUserName), $"El nombre de usuario '{userName}' no es válido.");

        public override IdentityError InvalidEmail(string? email) =>
            Error(nameof(InvalidEmail), $"El email '{email}' no es válido.");

        public override IdentityError DuplicateUserName(string userName) =>
            Error(nameof(DuplicateUserName), $"El nombre de usuario '{userName}' ya está en uso.");

        public override IdentityError DuplicateEmail(string email) =>
            Error(nameof(DuplicateEmail), $"Ya existe un usuario con el email '{email}'.");

        public override IdentityError InvalidRoleName(string? role) =>
            Error(nameof(InvalidRoleName), $"El nombre de rol '{role}' no es válido.");

        public override IdentityError DuplicateRoleName(string role) =>
            Error(nameof(DuplicateRoleName), $"Ya existe un rol llamado '{role}'.");

        public override IdentityError UserAlreadyInRole(string role) =>
            Error(nameof(UserAlreadyInRole), $"El usuario ya tiene el rol '{role}'.");

        public override IdentityError UserNotInRole(string role) =>
            Error(nameof(UserNotInRole), $"El usuario no tiene el rol '{role}'.");

        public override IdentityError PasswordTooShort(int length) =>
            Error(nameof(PasswordTooShort), $"La contraseña debe tener al menos {length} caracteres.");

        public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) =>
            Error(nameof(PasswordRequiresUniqueChars), $"La contraseña debe tener al menos {uniqueChars} caracteres distintos.");

        public override IdentityError PasswordRequiresNonAlphanumeric() =>
            Error(nameof(PasswordRequiresNonAlphanumeric), "La contraseña debe tener al menos un símbolo (por ejemplo !, @, #).");

        public override IdentityError PasswordRequiresDigit() =>
            Error(nameof(PasswordRequiresDigit), "La contraseña debe tener al menos un número.");

        public override IdentityError PasswordRequiresLower() =>
            Error(nameof(PasswordRequiresLower), "La contraseña debe tener al menos una letra minúscula.");

        public override IdentityError PasswordRequiresUpper() =>
            Error(nameof(PasswordRequiresUpper), "La contraseña debe tener al menos una letra mayúscula.");
    }
}

