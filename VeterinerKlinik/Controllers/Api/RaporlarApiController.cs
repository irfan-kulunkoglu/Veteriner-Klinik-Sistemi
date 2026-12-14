using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api
{
    // REST API: yönetim raporları (yalnızca Admin; diğer roller 403, girişsiz 401).
    [ApiController]
    [Route("api/raporlar")]
    [Authorize(Roles = Roller.Admin)]
    public class RaporlarApiController(RandevuServisi randevuServisi) : ControllerBase
    {
        // GET api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31
        // Hizmet türüne göre randevu sayısı ve ciro.
        [HttpGet("hizmetler")]
        public async Task<ActionResult<HizmetRaporuDto>> Hizmetler([FromQuery] DateOnly? baslangic, [FromQuery] DateOnly? bitis)
        {
            if (baslangic > bitis)
            {
                return BadRequest(new HataDto("Başlangıç tarihi bitiş tarihinden sonra olamaz."));
            }
            return Ok(await randevuServisi.HizmetRaporuAsync(baslangic, bitis));
        }
    }
}
