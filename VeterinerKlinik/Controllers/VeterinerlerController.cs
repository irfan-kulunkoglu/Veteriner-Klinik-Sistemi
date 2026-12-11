using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Helpers;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    // Veteriner CRUD + müsaitlik saatleri. Liste ve detay herkese açık, değişiklikler yalnızca Admin'e.
    [Authorize(Roles = Roller.Admin)]
    public class VeterinerlerController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager) : Controller
    {
        // GET: /Veterinerler
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var veterinerler = await context.Veterinerler
                .Include(v => v.Hizmetler)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();
            return View(veterinerler);
        }

        // GET: /Veterinerler/Details/5  (müsaitlik saatleri de burada yönetilir)
        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            var veteriner = await context.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.MusaitlikSaatleri)
                .Include(v => v.Kullanici)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null)
            {
                return NotFound();
            }

            ViewBag.Gunler = Gunler.SecimListesi();
            return View(veteriner);
        }

        // GET: /Veterinerler/Create
        public async Task<IActionResult> Create()
        {
            var model = new VeterinerFormViewModel { TumHizmetler = await TumHizmetleriGetir() };
            return View(model);
        }

        // POST: /Veterinerler/Create
        // Hekim kaydıyla birlikte hekimin giriş hesabı da açılır ve "Veteriner" rolü verilir.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VeterinerFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.TumHizmetler = await TumHizmetleriGetir();
                return View(model);
            }

            // Hesap oluşturma ve hekim kaydı "ya hep ya hiç" olmalı: biri başarısız olursa
            // diğeri de geri alınsın, ortada hekimi olmayan bir hesap kalmasın (transaction).
            await using var islem = await context.Database.BeginTransactionAsync();

            var kullanici = new IdentityUser { UserName = model.Email, Email = model.Email, EmailConfirmed = true };
            var sonuc = await userManager.CreateAsync(kullanici, model.Sifre!);
            if (!sonuc.Succeeded)
            {
                foreach (var hata in sonuc.Errors)
                {
                    ModelState.AddModelError(string.Empty, hata.Description);
                }
                model.TumHizmetler = await TumHizmetleriGetir();
                return View(model);
            }
            await userManager.AddToRoleAsync(kullanici, Roller.Veteriner);

            var veteriner = new Veteriner
            {
                AdSoyad = model.AdSoyad,
                UzmanlikAlanlari = model.UzmanlikAlanlari,
                KullaniciId = kullanici.Id,
                // Seçili Id'lere karşılık gelen hizmetleri veritabanından alıp ilişkilendiriyoruz.
                // EF Core bunun için HizmetVeteriner ara tablosuna satırlar ekler.
                Hizmetler = await context.Hizmetler
                    .Where(h => model.SeciliHizmetIdleri.Contains(h.Id))
                    .ToListAsync()
            };
            context.Veterinerler.Add(veteriner);
            await context.SaveChangesAsync();

            await islem.CommitAsync();

            TempData["Mesaj"] = $"{veteriner.AdSoyad} eklendi. Hekim {model.Email} ile giriş yapabilir.";
            return RedirectToAction(nameof(Details), new { id = veteriner.Id });
        }

        // GET: /Veterinerler/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var veteriner = await context.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.Kullanici)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null)
            {
                return NotFound();
            }

            // Entity -> ViewModel
            var model = new VeterinerFormViewModel
            {
                Id = veteriner.Id,
                AdSoyad = veteriner.AdSoyad,
                UzmanlikAlanlari = veteriner.UzmanlikAlanlari,
                SeciliHizmetIdleri = veteriner.Hizmetler.Select(h => h.Id).ToList(),
                Email = veteriner.Kullanici?.Email,   // yalnızca bilgi olarak gösterilir
                TumHizmetler = await TumHizmetleriGetir()
            };
            return View(model);
        }

        // POST: /Veterinerler/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, VeterinerFormViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            // Düzenlemede hesap bilgileri değiştirilmiyor; bu alanların zorunluluk kuralını kaldırıyoruz.
            ModelState.Remove(nameof(VeterinerFormViewModel.Email));
            ModelState.Remove(nameof(VeterinerFormViewModel.Sifre));

            if (!ModelState.IsValid)
            {
                model.TumHizmetler = await TumHizmetleriGetir();
                return View(model);
            }

            var veteriner = await context.Veterinerler
                .Include(v => v.Hizmetler)   // mevcut hizmetleri yüklemeliyiz ki EF neyin silindiğini bilsin
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null)
            {
                return NotFound();
            }

            veteriner.AdSoyad = model.AdSoyad;
            veteriner.UzmanlikAlanlari = model.UzmanlikAlanlari;

            // Hizmet listesini baştan kur: EF Core eski listeyle karşılaştırıp ara tabloda
            // gereken satırları siler/ekler.
            veteriner.Hizmetler.Clear();
            var seciliHizmetler = await context.Hizmetler
                .Where(h => model.SeciliHizmetIdleri.Contains(h.Id))
                .ToListAsync();
            foreach (var hizmet in seciliHizmetler)
            {
                veteriner.Hizmetler.Add(hizmet);
            }

            await context.SaveChangesAsync();
            TempData["Mesaj"] = $"{veteriner.AdSoyad} güncellendi.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: /Veterinerler/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var veteriner = await context.Veterinerler
                .Include(v => v.Kullanici)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null)
            {
                return NotFound();
            }

            ViewBag.RandevuSayisi = await context.Randevular.CountAsync(r => r.VeterinerId == id);
            return View(veteriner);
        }

        // POST: /Veterinerler/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var veteriner = await context.Veterinerler.FindAsync(id);
            if (veteriner == null)
            {
                return NotFound();
            }

            // Randevusu olan hekim silinemez (DbContext'te Restrict).
            if (await context.Randevular.AnyAsync(r => r.VeterinerId == id))
            {
                TempData["Hata"] = $"{veteriner.AdSoyad} hekimine ait randevular olduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            // Hekim silinince müsaitlik saatleri ve hizmet bağlantıları cascade ile silinir.
            context.Veterinerler.Remove(veteriner);
            await context.SaveChangesAsync();

            // Hekimin giriş hesabını da kaldır; yoksa "Veteriner" rolünde sahipsiz bir hesap kalırdı.
            if (veteriner.KullaniciId != null)
            {
                var kullanici = await userManager.FindByIdAsync(veteriner.KullaniciId);
                if (kullanici != null)
                {
                    await userManager.DeleteAsync(kullanici);
                }
            }

            TempData["Mesaj"] = $"{veteriner.AdSoyad} silindi.";
            return RedirectToAction(nameof(Index));
        }

        // ---------------- Müsaitlik saatleri ----------------

        // POST: /Veterinerler/MusaitlikEkle  (Details sayfasındaki formdan gelir)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikEkle([Bind("VeterinerId,Gun,BaslangicSaati,BitisSaati")] VeterinerMusaitlik musaitlik)
        {
            if (!await context.Veterinerler.AnyAsync(v => v.Id == musaitlik.VeterinerId))
            {
                return NotFound();
            }

            // Hatalar burada toplanıyor; varsa Details sayfasında gösterilecek.
            var hatalar = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();

            if (hatalar.Count == 0)
            {
                // Kural 1: Müsaitlik, kliniğin o günkü çalışma saatleri içinde olmalı.
                var klinik = await context.CalismaSaatleri.FirstOrDefaultAsync(c => c.Gun == musaitlik.Gun);
                if (klinik == null)
                {
                    hatalar.Add($"Klinik {Gunler.Ad(musaitlik.Gun)} günü kapalı.");
                }
                else if (musaitlik.BaslangicSaati < klinik.AcilisSaati || musaitlik.BitisSaati > klinik.KapanisSaati)
                {
                    hatalar.Add($"Klinik {Gunler.Ad(musaitlik.Gun)} günü " +
                                $"{klinik.AcilisSaati:HH:mm} - {klinik.KapanisSaati:HH:mm} arası açık.");
                }

                // Kural 2: Aynı hekimin aynı gündeki başka bir aralığıyla çakışmamalı.
                // İki aralık çakışır <=> (A başlangıcı < B bitişi) VE (B başlangıcı < A bitişi)
                bool cakisma = await context.VeterinerMusaitlikleri.AnyAsync(m =>
                    m.VeterinerId == musaitlik.VeterinerId &&
                    m.Gun == musaitlik.Gun &&
                    m.BaslangicSaati < musaitlik.BitisSaati &&
                    musaitlik.BaslangicSaati < m.BitisSaati);
                if (cakisma)
                {
                    hatalar.Add("Bu aralık hekimin aynı gündeki başka bir müsaitlik aralığıyla çakışıyor.");
                }
            }

            if (hatalar.Count > 0)
            {
                TempData["Hata"] = string.Join(" ", hatalar);
            }
            else
            {
                context.VeterinerMusaitlikleri.Add(musaitlik);
                await context.SaveChangesAsync();
                TempData["Mesaj"] = "Müsaitlik saati eklendi.";
            }

            return RedirectToAction(nameof(Details), new { id = musaitlik.VeterinerId });
        }

        // POST: /Veterinerler/MusaitlikSil/7
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikSil(int id)
        {
            var musaitlik = await context.VeterinerMusaitlikleri.FindAsync(id);
            if (musaitlik == null)
            {
                return NotFound();
            }

            context.VeterinerMusaitlikleri.Remove(musaitlik);
            await context.SaveChangesAsync();
            TempData["Mesaj"] = "Müsaitlik saati silindi.";
            return RedirectToAction(nameof(Details), new { id = musaitlik.VeterinerId });
        }

        private Task<List<Hizmet>> TumHizmetleriGetir() =>
            context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
    }
}
