using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinik.Helpers
{
    // Identity, kullanıcı oluştururken çıkan hataları (aynı e-posta, kısa parola...) İngilizce üretir.
    // Bu mesajlar IdentityErrorDescriber sınıfından gelir. Alt sınıf yazıp ilgili metotları
    // ezerek (override) Türkçe mesaj veriyoruz. Program.cs'de AddErrorDescriber ile kaydedilir.
    // Yalnızca bu projede kullanıcının karşılaşabileceği hatalar Türkçeleştirildi.
    public class TurkceIdentityHatalari : IdentityErrorDescriber
    {
        // Projede kullanıcı adı = e-posta olduğu için ikisi de aynı mesajı verir.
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
