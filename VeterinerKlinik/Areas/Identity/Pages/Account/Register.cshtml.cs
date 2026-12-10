using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VeterinerKlinik.Data;

namespace VeterinerKlinik.Areas.Identity.Pages.Account
{
    // Identity'nin hazır "Register" sayfası yerine kullanılan kendi kayıt sayfamız.
    // Aynı yolda (Areas/Identity/Pages/Account/Register) bir sayfa olduğu için Identity bunu kullanır.
    // Hazır sayfadan tek farkı: kayıt olan kişiye "Uye" rolünü vermesi (ve Türkçe olması).
    [AllowAnonymous]
    public class RegisterModel(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager) : PageModel
    {
        // Formdan gelen alanlar bu nesneye doldurulur.
        [BindProperty]
        public InputModel Input { get; set; } = new();

        // Kayıttan sonra dönülecek adres (ör. giriş gerektiren bir sayfadan gelindiyse).
        public string? ReturnUrl { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "E-posta zorunludur.")]
            [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
            [Display(Name = "E-posta")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "Parola zorunludur.")]
            [StringLength(100, MinimumLength = 3, ErrorMessage = "Parola en az {2} karakter olmalıdır.")]
            [DataType(DataType.Password)]
            [Display(Name = "Parola")]
            public string Password { get; set; } = string.Empty;

            [DataType(DataType.Password)]
            [Display(Name = "Parola (tekrar)")]
            [Compare(nameof(Password), ErrorMessage = "Parolalar eşleşmiyor.")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public void OnGet(string? returnUrl = null)
        {
            ReturnUrl = returnUrl;
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            ReturnUrl = returnUrl;
            returnUrl ??= Url.Content("~/");

            // Sunucu tarafı doğrulama: attribute kuralları sağlanmadıysa formu hatalarla geri göster.
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var kullanici = new IdentityUser { UserName = Input.Email, Email = Input.Email };
            var sonuc = await userManager.CreateAsync(kullanici, Input.Password);

            if (sonuc.Succeeded)
            {
                // Siteden kayıt olan herkes hayvan sahibidir: "Uye" rolünü veriyoruz.
                // Admin ve Veteriner rolleri buradan alınamaz; onları admin atar.
                await userManager.AddToRoleAsync(kullanici, Roller.Uye);

                await signInManager.SignInAsync(kullanici, isPersistent: false);

                // LocalRedirect yalnızca kendi sitemizdeki adreslere yönlendirir.
                // Böylece returnUrl'e dışarıdan kötü niyetli bir site adresi yazılamaz.
                return LocalRedirect(returnUrl);
            }

            // Örn. "bu e-posta zaten kayıtlı" gibi Identity hatalarını forma ekle.
            foreach (var hata in sonuc.Errors)
            {
                ModelState.AddModelError(string.Empty, hata.Description);
            }
            return Page();
        }
    }
}
