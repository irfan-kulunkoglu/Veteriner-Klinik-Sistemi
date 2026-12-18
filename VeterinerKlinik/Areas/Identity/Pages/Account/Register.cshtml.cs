using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VeterinerKlinik.Data;

namespace VeterinerKlinik.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class RegisterModel(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager) : PageModel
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

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var kullanici = new IdentityUser { UserName = Input.Email, Email = Input.Email };
            var sonuc = await userManager.CreateAsync(kullanici, Input.Password);

            if (sonuc.Succeeded)
            {
                await userManager.AddToRoleAsync(kullanici, Roller.Uye);

                await signInManager.SignInAsync(kullanici, isPersistent: false);

                return LocalRedirect(returnUrl);
            }

            foreach (var hata in sonuc.Errors)
            {
                ModelState.AddModelError(string.Empty, hata.Description);
            }
            return Page();
        }
    }
}
