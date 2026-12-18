using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Dtos;

namespace VeterinerKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/giris")]
    public class GirisApiController(SignInManager<IdentityUser> signInManager) : ControllerBase
    {
        [HttpPost]
        public async Task<IActionResult> Giris([FromBody] GirisDto istek)
        {
            signInManager.AuthenticationScheme = IdentityConstants.BearerScheme;

            var sonuc = await signInManager.PasswordSignInAsync(istek.Email!, istek.Sifre!,
                isPersistent: false, lockoutOnFailure: false);
            if (!sonuc.Succeeded)
            {
                return Unauthorized(new HataDto("E-posta veya şifre hatalı."));
            }

            return new EmptyResult();
        }
    }
}
