using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinik.Helpers
{
    public class TurkceIdentityHatalari : IdentityErrorDescriber
    {
        public override IdentityError DuplicateUserName(string userName) =>
            new() { Code = nameof(DuplicateUserName), Description = $"{userName} adresiyle zaten bir hesap var." };

        public override IdentityError DuplicateEmail(string email) =>
            new() { Code = nameof(DuplicateEmail), Description = $"{email} adresiyle zaten bir hesap var." };

        public override IdentityError InvalidUserName(string? userName) =>
            new() { Code = nameof(InvalidUserName), Description = $"{userName} geçerli bir kullanıcı adı değil." };

        public override IdentityError InvalidEmail(string? email) =>
            new() { Code = nameof(InvalidEmail), Description = $"{email} geçerli bir e-posta adresi değil." };

        public override IdentityError PasswordTooShort(int length) =>
            new() { Code = nameof(PasswordTooShort), Description = $"Parola en az {length} karakter olmalıdır." };

        public override IdentityError DefaultError() =>
            new() { Code = nameof(DefaultError), Description = "Beklenmeyen bir hata oluştu." };
    }
}
