using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    // Hizmet CRUD. Ekleme/düzenleme/silme yalnızca Admin'e açık;
    // liste ve detay herkese açık (ziyaretçi fiyatları görebilsin).
    [Authorize(Roles = Roller.Admin)]
    public class HizmetlerController(ApplicationDbContext context) : Controller
    {
        // GET: /Hizmetler
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var hizmetler = await context.Hizmetler
                .OrderBy(h => h.Ad)
                .ToListAsync();
            return View(hizmetler);
        }

        // GET: /Hizmetler/Details/5
        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            // Include: hizmeti verebilen veterinerleri de aynı sorguda getir (JOIN).
            var hizmet = await context.Hizmetler
                .Include(h => h.Veterinerler)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hizmet == null)
            {
                return NotFound();
            }
            return View(hizmet);
        }

        // GET: /Hizmetler/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: /Hizmetler/Create
        // [Bind]: formdan yalnızca bu alanlar alınır (overposting'e karşı).
        // [ValidateAntiForgeryToken]: formun gerçekten bizim sitemizden gönderildiğini doğrular (CSRF'e karşı).
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Ad,SureDakika,Ucret")] Hizmet hizmet)
        {
            if (!ModelState.IsValid)
            {
                return View(hizmet);
            }

            context.Hizmetler.Add(hizmet);
            await context.SaveChangesAsync();
            TempData["Mesaj"] = $"\"{hizmet.Ad}\" hizmeti eklendi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Hizmetler/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var hizmet = await context.Hizmetler.FindAsync(id);
            if (hizmet == null)
            {
                return NotFound();
            }
            return View(hizmet);
        }

        // POST: /Hizmetler/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,SureDakika,Ucret")] Hizmet hizmet)
        {
            // Adres çubuğundaki id ile formdaki id farklıysa istek değiştirilmiş demektir.
            if (id != hizmet.Id)
            {
                return NotFound();
            }
            if (!ModelState.IsValid)
            {
                return View(hizmet);
            }

            var mevcut = await context.Hizmetler.FindAsync(id);
            if (mevcut == null)
            {
                return NotFound();
            }

            // Not: Mevcut randevuların süre ve ücreti randevuya kopyalandığı için bu değişiklikten etkilenmez.
            mevcut.Ad = hizmet.Ad;
            mevcut.SureDakika = hizmet.SureDakika;
            mevcut.Ucret = hizmet.Ucret;
            await context.SaveChangesAsync();

            TempData["Mesaj"] = $"\"{mevcut.Ad}\" hizmeti güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Hizmetler/Delete/5  -> "Emin misiniz?" sayfası
        public async Task<IActionResult> Delete(int id)
        {
            var hizmet = await context.Hizmetler.FindAsync(id);
            if (hizmet == null)
            {
                return NotFound();
            }

            // Randevusu olan hizmet silinemez (DbContext'te Restrict). Kullanıcıya önceden söyleyelim.
            ViewBag.RandevuSayisi = await context.Randevular.CountAsync(r => r.HizmetId == id);
            return View(hizmet);
        }

        // POST: /Hizmetler/Delete/5
        // GET ve POST aynı parametreye sahip olamayacağı için metodun adı farklı, ActionName ile "Delete" yapılıyor.
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var hizmet = await context.Hizmetler.FindAsync(id);
            if (hizmet == null)
            {
                return NotFound();
            }

            if (await context.Randevular.AnyAsync(r => r.HizmetId == id))
            {
                TempData["Hata"] = $"\"{hizmet.Ad}\" hizmetine ait randevular olduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            context.Hizmetler.Remove(hizmet);
            await context.SaveChangesAsync();
            TempData["Mesaj"] = $"\"{hizmet.Ad}\" hizmeti silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
