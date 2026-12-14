using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api
{
    // REST API: evcil hayvanlar ve aşı takvimi. Sahiplik kontrolü servislerde:
    // üye yalnızca kendi hayvanlarını, personel tüm hayvanları görür.
    [ApiController]
    [Route("api/evcil-hayvanlar")]
    [Authorize]
    public class EvcilHayvanlarApiController(EvcilHayvanServisi hayvanServisi, AsiServisi asiServisi) : ControllerBase
    {
        // GET api/evcil-hayvanlar
        [HttpGet]
        public async Task<ActionResult<List<EvcilHayvanDto>>> Listele()
        {
            var hayvanlar = await hayvanServisi.ListeleAsync(User);
            return Ok(hayvanlar
                .Select(h => new EvcilHayvanDto(h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo))
                .ToList());
        }

        // GET api/evcil-hayvanlar/1/asi-takvimi
        // Aşı geçmişi + her aşının en son kaydına göre yaklaşan / geciken doz.
        [HttpGet("{id:int}/asi-takvimi")]
        public async Task<ActionResult<AsiTakvimiDto>> AsiTakvimi(int id)
        {
            var takvim = await asiServisi.TakvimAsync(id, User);
            if (takvim == null)
            {
                // Hayvan yok VEYA başkasının hayvanı: ikisi de 404 (kaydın varlığı da sızdırılmaz).
                return NotFound(new HataDto("Evcil hayvan bulunamadı."));
            }
            return Ok(takvim);
        }
    }
}
