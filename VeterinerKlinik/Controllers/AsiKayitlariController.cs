using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers
{
    // Aşı kaydı ekleme/düzenleme/silme yalnızca klinik personeline (Admin, Veteriner) açık.
    // Aşıların listelenmesi (Read) evcil hayvanın detay sayfasında yapılır; orayı sahibi de görür.
    // Roles = "Admin,Veteriner": virgül "veya" anlamına gelir.
    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    public class AsiKayitlariController(
        AsiServisi asiServisi,
        EvcilHayvanServisi hayvanServisi) : Controller
    {
        // GET: /AsiKayitlari/Create?hayvanId=5
        public async Task<IActionResult> Create(int hayvanId)
        {
            var hayvan = await hayvanServisi.GetirAsync(hayvanId, User);
            if (hayvan == null)
            {
                return NotFound();
            }
            ViewBag.HayvanAdi = hayvan.Ad;
            return View(new AsiKaydi
            {
                EvcilHayvanId = hayvanId,
                YapildigiTarih = DateOnly.FromDateTime(DateTime.Today)
            });
        }

        // POST: /AsiKayitlari/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("EvcilHayvanId,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi asi)
        {
            // Formdaki hayvan Id'si değiştirilmiş olabilir; hayvanın gerçekten var olduğunu kontrol et.
            var hayvan = await hayvanServisi.GetirAsync(asi.EvcilHayvanId, User);
            if (hayvan == null)
            {
                return NotFound();
            }
            if (!ModelState.IsValid)
            {
                ViewBag.HayvanAdi = hayvan.Ad;
                return View(asi);
            }

            await asiServisi.EkleAsync(asi);
            TempData["Mesaj"] = $"{hayvan.Ad} için {asi.AsiAdi} aşısı kaydedildi.";
            return RedirectToAction("Details", "EvcilHayvanlar", new { id = asi.EvcilHayvanId });
        }

        // GET: /AsiKayitlari/Edit/3
        public async Task<IActionResult> Edit(int id)
        {
            var asi = await asiServisi.GetirAsync(id, User);
            if (asi == null)
            {
                return NotFound();
            }
            ViewBag.HayvanAdi = asi.EvcilHayvan!.Ad;
            return View(asi);
        }

        // POST: /AsiKayitlari/Edit/3
        // Aşının hangi hayvana ait olduğu değiştirilemez; bu yüzden EvcilHayvanId Bind'da yok.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi form)
        {
            if (id != form.Id)
            {
                return NotFound();
            }

            var asi = await asiServisi.GetirAsync(id, User);
            if (asi == null)
            {
                return NotFound();
            }
            if (!ModelState.IsValid)
            {
                form.EvcilHayvanId = asi.EvcilHayvanId;
                ViewBag.HayvanAdi = asi.EvcilHayvan!.Ad;
                return View(form);
            }

            asi.AsiAdi = form.AsiAdi;
            asi.YapildigiTarih = form.YapildigiTarih;
            asi.SonrakiDozTarihi = form.SonrakiDozTarihi;
            await asiServisi.KaydetAsync();

            TempData["Mesaj"] = $"{asi.AsiAdi} aşı kaydı güncellendi.";
            return RedirectToAction("Details", "EvcilHayvanlar", new { id = asi.EvcilHayvanId });
        }

        // GET: /AsiKayitlari/Delete/3
        public async Task<IActionResult> Delete(int id)
        {
            var asi = await asiServisi.GetirAsync(id, User);
            if (asi == null)
            {
                return NotFound();
            }
            return View(asi);
        }

        // POST: /AsiKayitlari/Delete/3
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var asi = await asiServisi.GetirAsync(id, User);
            if (asi == null)
            {
                return NotFound();
            }

            await asiServisi.SilAsync(asi);
            TempData["Mesaj"] = $"{asi.AsiAdi} aşı kaydı silindi.";
            return RedirectToAction("Details", "EvcilHayvanlar", new { id = asi.EvcilHayvanId });
        }
    }
}
