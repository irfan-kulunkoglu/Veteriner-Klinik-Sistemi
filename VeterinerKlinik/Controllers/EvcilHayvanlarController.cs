using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers
{
    [Authorize]
    public class EvcilHayvanlarController(
        EvcilHayvanServisi hayvanServisi,
        IWebHostEnvironment ortam) : Controller
    {
        private const long EnBuyukFotografBoyutu = 2 * 1024 * 1024;
        private static readonly string[] IzinliUzantilar = [".jpg", ".jpeg", ".png", ".webp"];

        public async Task<IActionResult> Index()
        {
            return View(await hayvanServisi.ListeleAsync(User));
        }

        public async Task<IActionResult> Details(int id)
        {
            var hayvan = await hayvanServisi.GetirAsync(id, User);
            if (hayvan == null)
            {
                return NotFound();
            }
            return View(hayvan);
        }

        [Authorize(Roles = Roller.Uye)]
        public IActionResult Create()
        {
            return View(new EvcilHayvan { DogumTarihi = DateOnly.FromDateTime(DateTime.Today) });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roller.Uye)]
        public async Task<IActionResult> Create([Bind("Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan hayvan, IFormFile? fotograf)
        {
            FotografiDogrula(fotograf);
            if (!ModelState.IsValid)
            {
                return View(hayvan);
            }

            if (fotograf != null)
            {
                hayvan.FotografYolu = await FotografiKaydet(fotograf);
            }

            await hayvanServisi.EkleAsync(hayvan, User);
            TempData["Mesaj"] = $"{hayvan.Ad} kaydedildi.";
            return RedirectToAction(nameof(Details), new { id = hayvan.Id });
        }

        public async Task<IActionResult> Edit(int id)
        {
            var hayvan = await hayvanServisi.GetirAsync(id, User);
            if (hayvan == null)
            {
                return NotFound();
            }
            if (!EvcilHayvanServisi.DuzenleyebilirMi(hayvan, User))
            {
                return Forbid();
            }
            return View(hayvan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan form,
            IFormFile? fotograf, bool fotografiKaldir = false)
        {
            if (id != form.Id)
            {
                return NotFound();
            }

            var hayvan = await hayvanServisi.GetirAsync(id, User);
            if (hayvan == null)
            {
                return NotFound();
            }
            if (!EvcilHayvanServisi.DuzenleyebilirMi(hayvan, User))
            {
                return Forbid();
            }

            FotografiDogrula(fotograf);
            if (!ModelState.IsValid)
            {
                form.FotografYolu = hayvan.FotografYolu;
                return View(form);
            }

            hayvan.Ad = form.Ad;
            hayvan.Tur = form.Tur;
            hayvan.Irk = form.Irk;
            hayvan.DogumTarihi = form.DogumTarihi;
            hayvan.Kilo = form.Kilo;

            if (fotograf != null || fotografiKaldir)
            {
                FotografiSil(hayvan.FotografYolu);
                hayvan.FotografYolu = fotograf != null ? await FotografiKaydet(fotograf) : null;
            }

            await hayvanServisi.KaydetAsync();
            TempData["Mesaj"] = $"{hayvan.Ad} güncellendi.";
            return RedirectToAction(nameof(Details), new { id });
        }

        public async Task<IActionResult> Delete(int id)
        {
            var hayvan = await hayvanServisi.GetirAsync(id, User);
            if (hayvan == null)
            {
                return NotFound();
            }
            if (!EvcilHayvanServisi.DuzenleyebilirMi(hayvan, User))
            {
                return Forbid();
            }
            ViewBag.RandevusuVar = await hayvanServisi.RandevusuVarMiAsync(id);
            return View(hayvan);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var hayvan = await hayvanServisi.GetirAsync(id, User);
            if (hayvan == null)
            {
                return NotFound();
            }
            if (!EvcilHayvanServisi.DuzenleyebilirMi(hayvan, User))
            {
                return Forbid();
            }
            if (await hayvanServisi.RandevusuVarMiAsync(id))
            {
                TempData["Hata"] = $"{hayvan.Ad} adına randevu kaydı olduğu için silinemez.";
                return RedirectToAction(nameof(Details), new { id });
            }

            FotografiSil(hayvan.FotografYolu);
            await hayvanServisi.SilAsync(hayvan);
            TempData["Mesaj"] = $"{hayvan.Ad} silindi.";
            return RedirectToAction(nameof(Index));
        }

        private void FotografiDogrula(IFormFile? fotograf)
        {
            if (fotograf == null)
            {
                return;
            }
            var uzanti = Path.GetExtension(fotograf.FileName).ToLowerInvariant();
            if (!IzinliUzantilar.Contains(uzanti))
            {
                ModelState.AddModelError("fotograf", "Yalnızca JPG, PNG veya WEBP dosyası yükleyebilirsiniz.");
            }
            if (fotograf.Length > EnBuyukFotografBoyutu)
            {
                ModelState.AddModelError("fotograf", "Fotoğraf en fazla 2 MB olabilir.");
            }
        }

        private async Task<string> FotografiKaydet(IFormFile fotograf)
        {
            var klasor = Path.Combine(ortam.WebRootPath, "uploads", "hayvanlar");
            Directory.CreateDirectory(klasor);

            var dosyaAdi = Guid.NewGuid() + Path.GetExtension(fotograf.FileName).ToLowerInvariant();
            await using var akis = System.IO.File.Create(Path.Combine(klasor, dosyaAdi));
            await fotograf.CopyToAsync(akis);

            return "/uploads/hayvanlar/" + dosyaAdi;
        }

        private void FotografiSil(string? yol)
        {
            if (string.IsNullOrEmpty(yol))
            {
                return;
            }
            var tamYol = Path.Combine(ortam.WebRootPath, yol.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(tamYol))
            {
                System.IO.File.Delete(tamYol);
            }
        }
    }
}
