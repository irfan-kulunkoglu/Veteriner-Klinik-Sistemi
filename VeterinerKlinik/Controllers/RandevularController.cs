using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers
{
    // Randevu sayfaları. Controller yalnızca formu alır, servisi çağırır ve sonucu gösterir;
    // "uygun mu, yetkisi var mı" kararlarının hepsi RandevuServisi'nde.
    [Authorize]
    public class RandevularController(
        RandevuServisi randevuServisi,
        EvcilHayvanServisi hayvanServisi,
        ApplicationDbContext context) : Controller
    {
        // GET: /Randevular  -> rolüne göre: üye kendi, hekim kendisine alınan, admin tüm randevular
        public async Task<IActionResult> Index()
        {
            return View(await randevuServisi.ListeleAsync(User));
        }

        // GET: /Randevular/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var randevu = await randevuServisi.GetirAsync(id, User);
            if (randevu == null)
            {
                return NotFound();
            }
            return View(randevu);
        }

        // GET: /Randevular/Create  -> randevuyu hayvan sahibi (üye) alır
        [Authorize(Roles = Roller.Uye)]
        public async Task<IActionResult> Create()
        {
            await FormListeleriniHazirla();
            return View(new RandevuFormViewModel());
        }

        // POST: /Randevular/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roller.Uye)]
        public async Task<IActionResult> Create(RandevuFormViewModel model)
        {
            if (ModelState.IsValid)
            {
                var sonuc = await randevuServisi.OlusturAsync(
                    model.EvcilHayvanId!.Value, model.HizmetId!.Value, model.VeterinerId!.Value,
                    model.BaslangicZamani!.Value, User);

                if (sonuc.Basarili)
                {
                    TempData["Mesaj"] = "Randevu talebiniz alındı. Onaylandığında durumu \"Onaylandı\" olacak.";
                    return RedirectToAction(nameof(Details), new { id = sonuc.Randevu!.Id });
                }

                // Uygun değilse servis nedenini söyler; formun üstünde gösteriyoruz.
                ModelState.AddModelError(string.Empty, sonuc.Hata!);
            }

            await FormListeleriniHazirla();
            return View(model);
        }

        // GET: /Randevular/Edit/5  -> bekleyen randevunun saatini/hekimini/hizmetini değiştirme
        public async Task<IActionResult> Edit(int id)
        {
            var randevu = await randevuServisi.GetirAsync(id, User);
            if (randevu == null)
            {
                return NotFound();
            }
            if (!RandevuServisi.DuzenleyebilirMi(randevu, User))
            {
                return Forbid();
            }

            await FormListeleriniHazirla();
            ViewBag.HayvanAdi = randevu.EvcilHayvan!.Ad;
            return View(new RandevuFormViewModel
            {
                Id = randevu.Id,
                EvcilHayvanId = randevu.EvcilHayvanId,
                HizmetId = randevu.HizmetId,
                VeterinerId = randevu.VeterinerId,
                BaslangicZamani = randevu.BaslangicZamani
            });
        }

        // POST: /Randevular/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, RandevuFormViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            // Hayvan düzenlemede değiştirilemez; formda gönderilmiyor, doğrulamadan çıkar.
            ModelState.Remove(nameof(RandevuFormViewModel.EvcilHayvanId));

            if (ModelState.IsValid)
            {
                var sonuc = await randevuServisi.GuncelleAsync(
                    id, model.HizmetId!.Value, model.VeterinerId!.Value, model.BaslangicZamani!.Value, User);

                if (sonuc.Basarili)
                {
                    TempData["Mesaj"] = "Randevu güncellendi.";
                    return RedirectToAction(nameof(Details), new { id });
                }
                ModelState.AddModelError(string.Empty, sonuc.Hata!);
            }

            var randevu = await randevuServisi.GetirAsync(id, User);
            if (randevu == null)
            {
                return NotFound();
            }
            await FormListeleriniHazirla();
            ViewBag.HayvanAdi = randevu.EvcilHayvan!.Ad;
            return View(model);
        }

        // POST: /Randevular/Onayla/5  (Admin veya randevunun hekimi)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
        public Task<IActionResult> Onayla(int id) => DurumDegistir(id, RandevuDurumu.Onaylandi, "Randevu onaylandı.");

        // POST: /Randevular/Reddet/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
        public Task<IActionResult> Reddet(int id) => DurumDegistir(id, RandevuDurumu.Reddedildi, "Randevu reddedildi.");

        private async Task<IActionResult> DurumDegistir(int id, RandevuDurumu yeniDurum, string basariMesaji)
        {
            var sonuc = await randevuServisi.DurumDegistirAsync(id, yeniDurum, User);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = basariMesaji;
            }
            else
            {
                // Görme yetkisi olmayan randevu için servis "bulunamadı" der -> 404 (başkasının randevusu ifşa olmaz)
                if (sonuc.Bulunamadi)
                {
                    return NotFound();
                }
                TempData["Hata"] = sonuc.Hata;
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: /Randevular/MuayeneNotu/5  -> hekim muayeneyi tamamlar (veya notu düzeltir)
        [Authorize(Roles = Roller.Veteriner)]
        public async Task<IActionResult> MuayeneNotu(int id)
        {
            var randevu = await randevuServisi.GetirAsync(id, User);
            if (randevu == null)
            {
                return NotFound();
            }
            if (!RandevuServisi.NotGirebilirMi(randevu, User))
            {
                return Forbid();
            }
            return View(new MuayeneNotuViewModel { Id = id, MuayeneNotu = randevu.MuayeneNotu, Randevu = randevu });
        }

        // POST: /Randevular/MuayeneNotu/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roller.Veteriner)]
        public async Task<IActionResult> MuayeneNotu(int id, MuayeneNotuViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var sonuc = await randevuServisi.MuayeneNotuKaydetAsync(id, model.MuayeneNotu!, User);
                if (sonuc.Basarili)
                {
                    TempData["Mesaj"] = "Muayene notu kaydedildi, randevu tamamlandı.";
                    return RedirectToAction(nameof(Details), new { id });
                }
                if (sonuc.Bulunamadi)
                {
                    return NotFound();
                }
                ModelState.AddModelError(string.Empty, sonuc.Hata!);
            }

            // Hata varsa formu, randevu bilgisiyle birlikte yeniden göster.
            model.Randevu = await randevuServisi.GetirAsync(id, User);
            if (model.Randevu == null)
            {
                return NotFound();
            }
            return View(model);
        }

        // GET: /Randevular/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var randevu = await randevuServisi.GetirAsync(id, User);
            if (randevu == null)
            {
                return NotFound();
            }
            if (!RandevuServisi.SilebilirMi(randevu, User))
            {
                return Forbid();
            }
            return View(randevu);
        }

        // POST: /Randevular/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var sonuc = await randevuServisi.SilAsync(id, User);
            if (!sonuc.Basarili)
            {
                if (sonuc.Bulunamadi)
                {
                    return NotFound();
                }
                TempData["Hata"] = sonuc.Hata;
                return RedirectToAction(nameof(Details), new { id });
            }
            TempData["Mesaj"] = User.IsInRole(Roller.Admin) ? "Randevu silindi." : "Randevunuz iptal edildi.";
            return RedirectToAction(nameof(Index));
        }

        // Formdaki açılır listelerin verileri (yalnızca okuma).
        private async Task FormListeleriniHazirla()
        {
            ViewBag.Hayvanlar = await hayvanServisi.ListeleAsync(User);   // üyenin kendi hayvanları
            ViewBag.Hizmetler = await context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
            ViewBag.Veterinerler = await context.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.MusaitlikSaatleri)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();
        }
    }
}
