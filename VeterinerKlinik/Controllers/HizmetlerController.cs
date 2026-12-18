using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    [Authorize(Roles = Roller.Admin)]
    public class HizmetlerController(ApplicationDbContext context) : Controller
    {
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var hizmetler = await context.Hizmetler
                .OrderBy(h => h.Ad)
                .ToListAsync();
            return View(hizmetler);
        }

        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            var hizmet = await context.Hizmetler
                .Include(h => h.Veterinerler)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hizmet == null)
            {
                return NotFound();
            }
            return View(hizmet);
        }

        public IActionResult Create()
        {
            return View();
        }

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

        public async Task<IActionResult> Edit(int id)
        {
            var hizmet = await context.Hizmetler.FindAsync(id);
            if (hizmet == null)
            {
                return NotFound();
            }
            return View(hizmet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,SureDakika,Ucret")] Hizmet hizmet)
        {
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

            mevcut.Ad = hizmet.Ad;
            mevcut.SureDakika = hizmet.SureDakika;
            mevcut.Ucret = hizmet.Ucret;
            await context.SaveChangesAsync();

            TempData["Mesaj"] = $"\"{mevcut.Ad}\" hizmeti güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var hizmet = await context.Hizmetler.FindAsync(id);
            if (hizmet == null)
            {
                return NotFound();
            }

            ViewBag.RandevuSayisi = await context.Randevular.CountAsync(r => r.HizmetId == id);
            return View(hizmet);
        }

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
