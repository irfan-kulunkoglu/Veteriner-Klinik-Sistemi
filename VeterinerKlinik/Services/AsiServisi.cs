using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services
{
    // Aşı kayıtlarıyla ilgili iş ve yetki kuralları.
    //  - Aşı kaydını görme: hayvanı görebilen herkes (sahibi, Admin, Veteriner).
    //  - Aşı kaydı ekleme/düzenleme/silme: yalnızca klinik personeli (Admin, Veteriner).
    //  - Aşı takvimi (geçmiş + yaklaşan dozlar): MVC sayfası, REST API ve MCP aynı metodu kullanır.
    // Hayvanın sahiplik kuralı EvcilHayvanServisi'nde; burada tekrar yazmak yerine onu kullanıyoruz.
    public class AsiServisi(ApplicationDbContext context, EvcilHayvanServisi hayvanServisi)
    {
        public const int YaklasiyorGunSiniri = 30;
        public const string Gecikti = "Gecikti";
        public const string Yaklasiyor = "Yaklaşıyor";
        public const string Planlandi = "Planlandı";

        public static bool DuzenleyebilirMi(ClaimsPrincipal kullanici) =>
            EvcilHayvanServisi.PersonelMi(kullanici);

        // Sonraki doz tarihinin durumu: geçtiyse "Gecikti", 30 gün içindeyse "Yaklaşıyor", değilse "Planlandı".
        public static string DozDurumu(DateOnly sonrakiDoz, DateOnly bugun)
        {
            if (sonrakiDoz < bugun)
            {
                return Gecikti;
            }
            if (sonrakiDoz <= bugun.AddDays(YaklasiyorGunSiniri))
            {
                return Yaklasiyor;
            }
            return Planlandi;
        }

        // Aşı kaydını, hayvanın sahiplik kuralına göre getirir: üye başka üyenin
        // hayvanına ait aşı kaydının Id'sini yazsa bile null döner.
        public Task<AsiKaydi?> GetirAsync(int id, ClaimsPrincipal kullanici)
        {
            var sorgu = context.AsiKayitlari.Include(a => a.EvcilHayvan).AsQueryable();
            if (!EvcilHayvanServisi.PersonelMi(kullanici))
            {
                var kullaniciId = EvcilHayvanServisi.KullaniciId(kullanici);
                sorgu = sorgu.Where(a => a.EvcilHayvan!.SahipId == kullaniciId);
            }
            return sorgu.FirstOrDefaultAsync(a => a.Id == id);
        }

        // ---------------- Aşı takvimi (LINQ) ----------------

        // Hayvan yoksa veya kullanıcı göremiyorsa null döner (API bunu 404 yapar).
        public async Task<AsiTakvimiDto?> TakvimAsync(int hayvanId, ClaimsPrincipal kullanici)
        {
            var hayvan = await hayvanServisi.GetirAsync(hayvanId, kullanici);   // sahiplik kontrolü burada
            return hayvan == null ? null : TakvimOlustur(hayvan);
        }

        // Ada göre: kullanıcının görebildiği o adlı her hayvanın takvimi (bulunamazsa boş liste).
        public async Task<List<AsiTakvimiDto>> TakvimAsync(string hayvanAdi, ClaimsPrincipal kullanici)
        {
            var hayvanlar = await hayvanServisi.AdaGoreBulAsync(hayvanAdi, kullanici);
            return hayvanlar.Select(TakvimOlustur).ToList();
        }

        private static AsiTakvimiDto TakvimOlustur(EvcilHayvan hayvan)
        {
            var bugun = DateOnly.FromDateTime(DateTime.Today);

            // Geçmiş: en yeni aşı en üstte.
            var gecmis = hayvan.AsiKayitlari
                .OrderByDescending(a => a.YapildigiTarih)
                .Select(a => new AsiDto(a.Id, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi))
                .ToList();

            // Yaklaşan: her aşı türü için yalnızca EN SON yapılan kayda bakılır.
            // (Kuduz Ocak'ta yapıldıysa ve Aralık'ta tekrarlandıysa, Ocak kaydının "sonraki doz"u artık geçerli değil.)
            var yaklasan = hayvan.AsiKayitlari
                .GroupBy(a => a.AsiAdi)
                .Select(grup => grup.OrderByDescending(a => a.YapildigiTarih).First())
                .Where(a => a.SonrakiDozTarihi != null)
                .Select(a => new YaklasanAsiDto(
                    a.AsiAdi,
                    a.SonrakiDozTarihi!.Value,
                    a.SonrakiDozTarihi.Value.DayNumber - bugun.DayNumber,
                    DozDurumu(a.SonrakiDozTarihi.Value, bugun)))
                .OrderBy(a => a.SonrakiDozTarihi)
                .ToList();

            return new AsiTakvimiDto(hayvan.Id, hayvan.Ad, gecmis, yaklasan);
        }

        // ---------------- Yazma ----------------

        public async Task EkleAsync(AsiKaydi asi)
        {
            context.AsiKayitlari.Add(asi);
            await context.SaveChangesAsync();
        }

        public Task KaydetAsync() => context.SaveChangesAsync();

        public async Task SilAsync(AsiKaydi asi)
        {
            context.AsiKayitlari.Remove(asi);
            await context.SaveChangesAsync();
        }
    }
}
