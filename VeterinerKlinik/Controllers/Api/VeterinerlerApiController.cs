using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;

namespace VeterinerKlinik.Controllers.Api
{
    // REST API: hekim listesi (herkese açık; sitedeki Veterinerler sayfası gibi).
    // İş kuralı olmayan basit bir okuma olduğu için sorgu doğrudan burada.
    [ApiController]
    [Route("api/veterinerler")]
    public class VeterinerlerApiController(ApplicationDbContext context) : ControllerBase
    {
        // GET api/veterinerler             -> tüm hekimler
        // GET api/veterinerler?hizmetId=1  -> yalnızca o hizmeti verenler (LINQ filtresi)
        [HttpGet]
        public async Task<ActionResult<List<VeterinerDto>>> Listele([FromQuery] int? hizmetId)
        {
            var sorgu = context.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.MusaitlikSaatleri)
                .AsQueryable();
            if (hizmetId != null)
            {
                sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));
            }

            var hekimler = await sorgu.OrderBy(v => v.AdSoyad).ToListAsync();
            return Ok(hekimler.Select(VeterinerDto.Donustur).ToList());
        }
    }
}
