using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/raporlar")]
    [Authorize(Roles = Roller.Admin)]
    public class RaporlarApiController(RandevuServisi randevuServisi) : ControllerBase
    {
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
