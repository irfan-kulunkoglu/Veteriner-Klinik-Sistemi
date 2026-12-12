using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers
{
    // Evcil hayvan CRUD. Giriş yapmış herkes girebilir; KİMİN NEYİ görebileceğine
    // controller değil EvcilHayvanServisi karar verir (sahiplik kontrolü orada).
    [Authorize]
    public class EvcilHayvanlarController(
        EvcilHayvanServisi hayvanServisi,
        IWebHostEnvironment ortam) : Controller
    {
        private const long EnBuyukFotografBoyutu = 2 * 1024 * 1024;   // 2 MB
        private static readonly string[] IzinliUzantilar = [".jpg", ".jpeg", ".png", ".webp"];

        // GET: /EvcilHayvanlar  -> üye kendi hayvanlarını, personel hepsini görür
        public async Task<IActionResult> Index()
        {
            return View(await hayvanServisi.ListeleAsync(User));
        }

        // GET: /EvcilHayvanlar/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var hayvan = await hayvanServisi.GetirAsync(id, User);
            // Başka üyenin hayvanının id'si yazılırsa servis null döner -> 404.
            if (hayvan == null)
            {
                return NotFound();
            }
            return View(hayvan);
        }

        // GET: /EvcilHayvanlar/Create  -> hayvanı yalnızca sahibi (üye) ekler
        [Authorize(Roles = Roller.Uye)]
        public IActionResult Create()
        {
            return View(new EvcilHayvan { DogumTarihi = DateOnly.FromDateTime(DateTime.Today) });
        }

        // POST: /EvcilHayvanlar/Create
        // fotograf: formdaki <input type="file" name="fotograf"> alanı (isteğe bağlı).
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

            // Sahibi servis atar: giriş yapan kullanıcı.
            await hayvanServisi.EkleAsync(hayvan, User);
            TempData["Mesaj"] = $"{hayvan.Ad} kaydedildi.";
            return RedirectToAction(nameof(Details), new { id = hayvan.Id });
        }

        // GET: /EvcilHayvanlar/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var hayvan = await hayvanServisi.GetirAsync(id, User);
            if (hayvan == null)
            {
                return NotFound();
            }
            // Görebiliyor ama değiştiremiyor (ör. veteriner) -> "Erişim engellendi"
            if (!EvcilHayvanServisi.DuzenleyebilirMi(hayvan, User))
            {
                return Forbid();
            }
            return View(hayvan);
        }

        // POST: /EvcilHayvanlar/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan form,
            IFormFile? fotograf, bool fotografiKaldir = false)
        {
            if (id != form.Id)
            {
                return NotFound();
            }

            // Formdan gelen id'ye güvenmiyoruz: kaydı sahiplik kuralıyla veritabanından tekrar alıyoruz.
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
                form.FotografYolu = hayvan.FotografYolu;   // sayfada mevcut fotoğraf görünmeye devam etsin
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

        // GET: /EvcilHayvanlar/Delete/5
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

        // POST: /EvcilHayvanlar/Delete/5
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
            // Randevu geçmişi kaybolmasın diye randevusu olan hayvan silinmez.
            if (await hayvanServisi.RandevusuVarMiAsync(id))
            {
                TempData["Hata"] = $"{hayvan.Ad} adına randevu kaydı olduğu için silinemez.";
                return RedirectToAction(nameof(Details), new { id });
            }

            FotografiSil(hayvan.FotografYolu);
            await hayvanServisi.SilAsync(hayvan);   // aşı kayıtları cascade ile silinir
            TempData["Mesaj"] = $"{hayvan.Ad} silindi.";
            return RedirectToAction(nameof(Index));
        }

        // ---------------- Fotoğraf yardımcıları ----------------

        // Dosya türü ve boyutu sunucuda kontrol edilir (tarayıcıdaki "accept" kolayca atlatılabilir).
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

        // Dosya, wwwroot/uploads/hayvanlar klasörüne rastgele (Guid) bir adla kaydedilir.
        // Kullanıcının verdiği dosya adı kullanılmaz: aynı adlı dosyalar çakışmasın ve
        // "../../" gibi zararlı adlarla başka klasörlere yazılamasın.
        private async Task<string> FotografiKaydet(IFormFile fotograf)
        {
            var klasor = Path.Combine(ortam.WebRootPath, "uploads", "hayvanlar");
            Directory.CreateDirectory(klasor);

            var dosyaAdi = Guid.NewGuid() + Path.GetExtension(fotograf.FileName).ToLowerInvariant();
            await using var akis = System.IO.File.Create(Path.Combine(klasor, dosyaAdi));
            await fotograf.CopyToAsync(akis);

            return "/uploads/hayvanlar/" + dosyaAdi;   // veritabanına yazılacak, <img src> için kullanılacak yol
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
