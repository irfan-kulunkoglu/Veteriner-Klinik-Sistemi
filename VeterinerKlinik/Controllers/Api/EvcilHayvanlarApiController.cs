using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/evcil-hayvanlar")]
    [Authorize]
    public class EvcilHayvanlarApiController(EvcilHayvanServisi hayvanServisi, AsiServisi asiServisi) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<List<EvcilHayvanDto>>> Listele()
        {
            var hayvanlar = await hayvanServisi.ListeleAsync(User);
            return Ok(hayvanlar
                .Select(h => new EvcilHayvanDto(h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo))
                .ToList());
        }

        [HttpGet("{id:int}/asi-takvimi")]
        public async Task<ActionResult<AsiTakvimiDto>> AsiTakvimi(int id)
        {
            var takvim = await asiServisi.TakvimAsync(id, User);
            if (takvim == null)
            {
                return NotFound(new HataDto("Evcil hayvan bulunamadı."));
            }
            return Ok(takvim);
        }
    }
}
