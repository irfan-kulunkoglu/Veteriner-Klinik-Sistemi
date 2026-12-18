using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers
{
    [Authorize]
    public class RandevularController(
        RandevuServisi randevuServisi,
        EvcilHayvanServisi hayvanServisi,
        ApplicationDbContext context) : Controller
    {
        public async Task<IActionResult> Index()
        {
            return View(await randevuServisi.ListeleAsync(User));
        }

        public async Task<IActionResult> Details(int id)
        {
            var randevu = await randevuServisi.GetirAsync(id, User);
            if (randevu == null)
            {
                return NotFound();
            }
            return View(randevu);
        }

        [Authorize(Roles = Roller.Uye)]
        public async Task<IActionResult> Create()
        {
            await FormListeleriniHazirla();
            return View(new RandevuFormViewModel());
        }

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

                ModelState.AddModelError(string.Empty, sonuc.Hata!);
            }

            await FormListeleriniHazirla();
            return View(model);
        }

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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, RandevuFormViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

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

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
        public Task<IActionResult> Onayla(int id) => DurumDegistir(id, RandevuDurumu.Onaylandi, "Randevu onaylandı.");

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
                if (sonuc.Bulunamadi)
                {
                    return NotFound();
                }
                TempData["Hata"] = sonuc.Hata;
            }
            return RedirectToAction(nameof(Details), new { id });
        }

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

            model.Randevu = await randevuServisi.GetirAsync(id, User);
            if (model.Randevu == null)
            {
                return NotFound();
            }
            return View(model);
        }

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

        private async Task FormListeleriniHazirla()
        {
            ViewBag.Hayvanlar = await hayvanServisi.ListeleAsync(User);
            ViewBag.Hizmetler = await context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
            ViewBag.Veterinerler = await context.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.MusaitlikSaatleri)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();
        }
    }
}
