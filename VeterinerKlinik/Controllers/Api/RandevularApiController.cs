using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api
{
    // REST API: randevular. MVC'deki RandevularController ile AYNI servisi (RandevuServisi) kullanır;
    // yani çakışma ve yetki kuralları burada yeniden yazılmaz.
    //
    // [ApiController]: model doğrulaması başarısızsa action'a girmeden otomatik 400 döner,
    //                  [FromBody] JSON gövdesini okur.
    // ControllerBase: View desteği olmayan, yalnızca veri (JSON) döndüren controller.
    // Giriş, sitedeki giriş çereziyle yapılır; girişsiz istek 401, yetkisiz rol 403 alır (Program.cs).
    [ApiController]
    [Route("api/randevular")]
    [Authorize]
    public class RandevularApiController(RandevuServisi randevuServisi) : ControllerBase
    {
        // GET api/randevular?durum=Bekliyor&baslangic=2026-12-01&bitis=2026-12-31
        // Kullanıcının görebildiği randevular (üye: kendi hayvanları, hekim: kendisine alınanlar, admin: hepsi).
        [HttpGet]
        public async Task<ActionResult<List<RandevuDto>>> Listele(
            [FromQuery] RandevuDurumu? durum, [FromQuery] DateOnly? baslangic, [FromQuery] DateOnly? bitis)
        {
            if (baslangic > bitis)
            {
                return BadRequest(new HataDto("Başlangıç tarihi bitiş tarihinden sonra olamaz."));   // 400
            }
            var randevular = await randevuServisi.ListeleAsync(User, durum, baslangic, bitis);
            return Ok(randevular.Select(RandevuDto.Donustur).ToList());                              // 200
        }

        // GET api/randevular/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<RandevuDto>> Getir(int id)
        {
            var randevu = await randevuServisi.GetirAsync(id, User);
            if (randevu == null)
            {
                return NotFound(new HataDto("Randevu bulunamadı."));                                 // 404
            }
            return Ok(RandevuDto.Donustur(randevu));                                                 // 200
        }

        // GET api/randevular/uygun-saatler?hizmetId=1&tarih=2026-12-21
        // Girişsiz de kullanılabilir: kişisel veri içermez, yalnızca boş saatleri gösterir.
        [HttpGet("uygun-saatler")]
        [AllowAnonymous]
        public async Task<ActionResult<UygunSaatlerDto>> UygunSaatler([FromQuery] int? hizmetId, [FromQuery] DateOnly? tarih)
        {
            if (hizmetId == null || tarih == null)
            {
                return BadRequest(new HataDto("hizmetId ve tarih (yyyy-MM-dd) zorunludur."));       // 400
            }
            var sonuc = await randevuServisi.UygunSaatlerAsync(hizmetId.Value, tarih.Value);
            if (sonuc == null)
            {
                return NotFound(new HataDto("Hizmet bulunamadı."));                                  // 404
            }
            return Ok(sonuc);                                                                        // 200
        }

        // POST api/randevular   gövde: { "evcilHayvanId":1, "hizmetId":1, "veterinerId":2, "baslangicZamani":"2026-12-21T10:00" }
        // Randevuyu yalnızca üye kendi hayvanı için alır; "Bekliyor" durumunda oluşur.
        [HttpPost]
        [Authorize(Roles = Roller.Uye)]
        public async Task<ActionResult<RandevuDto>> Olustur([FromBody] RandevuOlusturDto istek)
        {
            var sonuc = await randevuServisi.OlusturAsync(istek.EvcilHayvanId!.Value, istek.HizmetId!.Value,
                istek.VeterinerId!.Value, istek.BaslangicZamani!.Value, User);
            if (!sonuc.Basarili)
            {
                // Çakışma, müsaitlik dışı saat vb. -> neden mesajıyla 400
                return BadRequest(new HataDto(sonuc.Hata!));
            }

            // Hayvan/hizmet/hekim adlarıyla birlikte tekrar oku ve 201 Created döndür.
            // CreatedAtAction cevaba "Location: /api/randevular/{id}" başlığını da ekler.
            var randevu = await randevuServisi.GetirAsync(sonuc.Randevu!.Id, User);
            return CreatedAtAction(nameof(Getir), new { id = randevu!.Id }, RandevuDto.Donustur(randevu)); // 201
        }

        // DELETE api/randevular/5   (üye: bekleyen randevusunu iptal eder; admin: her randevuyu siler)
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Sil(int id)
        {
            var sonuc = await randevuServisi.SilAsync(id, User);
            if (sonuc.Bulunamadi)
            {
                return NotFound(new HataDto(sonuc.Hata!));                                           // 404
            }
            if (!sonuc.Basarili)
            {
                return BadRequest(new HataDto(sonuc.Hata!));                                         // 400
            }
            return NoContent();                                                                      // 204
        }
    }
}
