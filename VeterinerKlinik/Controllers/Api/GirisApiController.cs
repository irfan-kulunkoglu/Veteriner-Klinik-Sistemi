using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Dtos;

namespace VeterinerKlinik.Controllers.Api
{
    // Program istemcileri (ör. MCP istemcisi) için giriş: e-posta ve şifre doğruysa bir
    // erişim anahtarı (bearer token) döner. Sitedeki giriş çerez kullanır; çerezi taşıyamayan
    // istemciler bu anahtarı her istekte "Authorization: Bearer <anahtar>" başlığıyla gönderir.
    //
    // POST api/giris   gövde: { "email": "uye1@test.com", "sifre": "..." }
    // 200 -> { "tokenType": "Bearer", "accessToken": "...", "expiresIn": 3600, "refreshToken": "..." }
    // 401 -> e-posta veya şifre hatalı
    [ApiController]
    [Route("api/giris")]
    public class GirisApiController(SignInManager<IdentityUser> signInManager) : ControllerBase
    {
        [HttpPost]
        public async Task<IActionResult> Giris([FromBody] GirisDto istek)
        {
            // Aynı SignInManager, çerez yerine "Bearer" şemasıyla oturum açsın.
            // Bu şema, kullanıcının Id'sini ve ROLLERİNİ şifreli bir anahtarın içine koyar.
            signInManager.AuthenticationScheme = IdentityConstants.BearerScheme;

            var sonuc = await signInManager.PasswordSignInAsync(istek.Email!, istek.Sifre!,
                isPersistent: false, lockoutOnFailure: false);
            if (!sonuc.Succeeded)
            {
                return Unauthorized(new HataDto("E-posta veya şifre hatalı."));
            }

            // Anahtarı içeren JSON cevabı, oturum açma sırasında Identity tarafından zaten yazıldı.
            return new EmptyResult();
        }
    }
}
