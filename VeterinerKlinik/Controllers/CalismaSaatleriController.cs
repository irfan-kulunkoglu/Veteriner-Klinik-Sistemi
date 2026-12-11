using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Helpers;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    // Kliniğin haftalık çalışma saatleri. Listeyi herkes görür, değişikliği yalnızca Admin yapar.
    // Kaydı olmayan gün "kapalı" sayılır.
    [Authorize(Roles = Roller.Admin)]
    public class CalismaSaatleriController(ApplicationDbContext context) : Controller
    {
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var saatler = await context.CalismaSaatleri.ToListAsync();
            // Veritabanında Pazar = 0 olduğu için sıralamayı bellekte Pazartesi'den başlatıyoruz.
            return View(saatler.OrderBy(c => Gunler.SiraNo(c.Gun)).ToList());
        }

        public IActionResult Create()
        {
            ViewBag.Gunler = Gunler.SecimListesi();
            // Formu makul varsayılanlarla aç (DayOfWeek'in varsayılanı Pazar olduğu için Pazartesi'yi seçiyoruz).
            return View(new CalismaSaati
            {
                Gun = DayOfWeek.Monday,
                AcilisSaati = new TimeOnly(9, 0),
                KapanisSaati = new TimeOnly(18, 0)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Gun,AcilisSaati,KapanisSaati")] CalismaSaati saat)
        {
            await GunTekrariniKontrolEt(saat);
            if (!ModelState.IsValid)
            {
                ViewBag.Gunler = Gunler.SecimListesi();
                return View(saat);
            }

            context.CalismaSaatleri.Add(saat);
            await context.SaveChangesAsync();
            TempData["Mesaj"] = $"{Gunler.Ad(saat.Gun)} günü için çalışma saati eklendi.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var saat = await context.CalismaSaatleri.FindAsync(id);
            if (saat == null)
            {
                return NotFound();
            }
            ViewBag.Gunler = Gunler.SecimListesi();
            return View(saat);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Gun,AcilisSaati,KapanisSaati")] CalismaSaati saat)
        {
            if (id != saat.Id)
            {
                return NotFound();
            }

            await GunTekrariniKontrolEt(saat);
            if (!ModelState.IsValid)
            {
                ViewBag.Gunler = Gunler.SecimListesi();
                return View(saat);
            }

            var mevcut = await context.CalismaSaatleri.FindAsync(id);
            if (mevcut == null)
            {
                return NotFound();
            }
            mevcut.Gun = saat.Gun;
            mevcut.AcilisSaati = saat.AcilisSaati;
            mevcut.KapanisSaati = saat.KapanisSaati;
            await context.SaveChangesAsync();

            TempData["Mesaj"] = $"{Gunler.Ad(saat.Gun)} günü güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var saat = await context.CalismaSaatleri.FindAsync(id);
            if (saat == null)
            {
                return NotFound();
            }
            return View(saat);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var saat = await context.CalismaSaatleri.FindAsync(id);
            if (saat == null)
            {
                return NotFound();
            }
            context.CalismaSaatleri.Remove(saat);
            await context.SaveChangesAsync();
            TempData["Mesaj"] = $"{Gunler.Ad(saat.Gun)} günü kapalı olarak işaretlendi.";
            return RedirectToAction(nameof(Index));
        }

        // Aynı gün için ikinci bir kayıt eklenmesin. Veritabanındaki benzersiz indeks de bunu engeller,
        // ama o durumda kullanıcı hata sayfası görürdü; burada anlaşılır bir mesaj veriyoruz.
        private async Task GunTekrariniKontrolEt(CalismaSaati saat)
        {
            bool varMi = await context.CalismaSaatleri.AnyAsync(c => c.Gun == saat.Gun && c.Id != saat.Id);
            if (varMi)
            {
                ModelState.AddModelError(nameof(CalismaSaati.Gun),
                    $"{Gunler.Ad(saat.Gun)} günü için zaten bir kayıt var. Onu düzenleyin.");
            }
        }
    }
}
