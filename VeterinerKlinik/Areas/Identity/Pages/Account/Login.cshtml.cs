using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VeterinerKlinik.Areas.Identity.Pages.Account
{
    // Identity'nin hazır (İngilizce) "Login" sayfası yerine kendi Türkçe giriş sayfamız.
    // Register'da olduğu gibi: aynı yolda bir sayfa olduğu için Identity bunu kullanır.
    [AllowAnonymous]
    public class LoginModel(SignInManager<IdentityUser> signInManager) : PageModel
    {
        [BindProperty]
        public InputModel Input { get; set; } = new();

        public string? ReturnUrl { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "E-posta zorunludur.")]
            [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
            [Display(Name = "E-posta")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "Parola zorunludur.")]
            [DataType(DataType.Password)]
            [Display(Name = "Parola")]
            public string Password { get; set; } = string.Empty;

            [Display(Name = "Beni hatırla")]
            public bool RememberMe { get; set; }
        }

        public void OnGet(string? returnUrl = null)
        {
            ReturnUrl = returnUrl;
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            ReturnUrl = returnUrl;
            returnUrl ??= Url.Content("~/");

            if (!ModelState.IsValid)
            {
                return Page();
            }

            // Kullanıcı adı olarak e-posta kullanılıyor (kayıtta UserName = Email).
            var sonuc = await signInManager.PasswordSignInAsync(
                Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: false);

            if (sonuc.Succeeded)
            {
                return LocalRedirect(returnUrl);   // yalnızca kendi sitemize yönlendirir
            }

            // Hangisinin yanlış olduğunu söylemiyoruz: böylece kayıtlı e-postalar tahmin edilemez.
            ModelState.AddModelError(string.Empty, "E-posta veya parola hatalı.");
            return Page();
        }
    }
}
