using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/randevular")]
    [Authorize]
    public class RandevularApiController(RandevuServisi randevuServisi) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<List<RandevuDto>>> Listele(
            [FromQuery] RandevuDurumu? durum, [FromQuery] DateOnly? baslangic, [FromQuery] DateOnly? bitis)
        {
            if (baslangic > bitis)
            {
                return BadRequest(new HataDto("Başlangıç tarihi bitiş tarihinden sonra olamaz."));
            }
            var randevular = await randevuServisi.ListeleAsync(User, durum, baslangic, bitis);
            return Ok(randevular.Select(RandevuDto.Donustur).ToList());
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<RandevuDto>> Getir(int id)
        {
            var randevu = await randevuServisi.GetirAsync(id, User);
            if (randevu == null)
            {
                return NotFound(new HataDto("Randevu bulunamadı."));
            }
            return Ok(RandevuDto.Donustur(randevu));
        }

        [HttpGet("uygun-saatler")]
        [AllowAnonymous]
        public async Task<ActionResult<UygunSaatlerDto>> UygunSaatler([FromQuery] int? hizmetId, [FromQuery] DateOnly? tarih)
        {
            if (hizmetId == null || tarih == null)
            {
                return BadRequest(new HataDto("hizmetId ve tarih (yyyy-MM-dd) zorunludur."));
            }
            var sonuc = await randevuServisi.UygunSaatlerAsync(hizmetId.Value, tarih.Value);
            if (sonuc == null)
            {
                return NotFound(new HataDto("Hizmet bulunamadı."));
            }
            return Ok(sonuc);
        }

        [HttpPost]
        [Authorize(Roles = Roller.Uye)]
        public async Task<ActionResult<RandevuDto>> Olustur([FromBody] RandevuOlusturDto istek)
        {
            var sonuc = await randevuServisi.OlusturAsync(istek.EvcilHayvanId!.Value, istek.HizmetId!.Value,
                istek.VeterinerId!.Value, istek.BaslangicZamani!.Value, User);
            if (!sonuc.Basarili)
            {
                return BadRequest(new HataDto(sonuc.Hata!));
            }

            var randevu = await randevuServisi.GetirAsync(sonuc.Randevu!.Id, User);
            return CreatedAtAction(nameof(Getir), new { id = randevu!.Id }, RandevuDto.Donustur(randevu));
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Sil(int id)
        {
            var sonuc = await randevuServisi.SilAsync(id, User);
            if (sonuc.Bulunamadi)
            {
                return NotFound(new HataDto(sonuc.Hata!));
            }
            if (!sonuc.Basarili)
            {
                return BadRequest(new HataDto(sonuc.Hata!));
            }
            return NoContent();
        }
    }
}
