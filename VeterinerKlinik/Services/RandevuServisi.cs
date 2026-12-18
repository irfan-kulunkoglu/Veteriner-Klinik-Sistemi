using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Helpers;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services
{
    // Bir servis işleminin sonucu: başarılı mı, değilse neden?
    // Controller, ileride REST API ve MCP aracı bu mesajı kullanıcıya aynen gösterebilir.
    // Bulunamadi: kayıt yok VEYA kullanıcının görme yetkisi yok (ikisi ayırt edilmez) -> 404.
    public record RandevuSonucu(bool Basarili, string? Hata = null, Randevu? Randevu = null, bool Bulunamadi = false)
    {
        public static RandevuSonucu Tamam(Randevu randevu) => new(true, null, randevu);
        public static RandevuSonucu Hatali(string hata) => new(false, hata);
        public static RandevuSonucu Yok() => new(false, "Randevu bulunamadı.", null, true);
    }

    // Randevu iş kuralları TEK YERDE:
    //  - Kim hangi randevuyu görebilir / değiştirebilir / onaylayabilir
    //  - Randevu saatinin uygunluğu (müsaitlik + hizmet süresi dahil çakışma)
    public class RandevuServisi(ApplicationDbContext context)
    {
        // ---------------- Yetki ----------------

        // Admin hepsini, Veteriner yalnızca kendisine alınan randevuları,
        // Üye yalnızca kendi hayvanlarının randevularını görür.
        public IQueryable<Randevu> GorulebilenRandevular(ClaimsPrincipal kullanici)
        {
            var sorgu = context.Randevular.AsQueryable();
            if (kullanici.IsInRole(Roller.Admin))
            {
                return sorgu;
            }
            var id = EvcilHayvanServisi.KullaniciId(kullanici);
            if (kullanici.IsInRole(Roller.Veteriner))
            {
                return sorgu.Where(r => r.Veteriner!.KullaniciId == id);
            }
            return sorgu.Where(r => r.EvcilHayvan!.SahipId == id);
        }

        // Onay/ret: Admin veya randevunun hekimi.
        public static bool OnaylayabilirMi(Randevu randevu, ClaimsPrincipal kullanici) =>
            kullanici.IsInRole(Roller.Admin) ||
            (kullanici.IsInRole(Roller.Veteriner) &&
             randevu.Veteriner?.KullaniciId == EvcilHayvanServisi.KullaniciId(kullanici));

        // Saat/hizmet/hekim değiştirme: yalnızca "Bekliyor" durumundayken, hayvan sahibi veya Admin.
        public static bool DuzenleyebilirMi(Randevu randevu, ClaimsPrincipal kullanici) =>
            randevu.Durum == RandevuDurumu.Bekliyor &&
            (kullanici.IsInRole(Roller.Admin) || SahibiMi(randevu, kullanici));

        // Silme: Admin her zaman; sahibi yalnızca "Bekliyor" iken (randevuyu iptal etmek).
        public static bool SilebilirMi(Randevu randevu, ClaimsPrincipal kullanici) =>
            kullanici.IsInRole(Roller.Admin) ||
            (SahibiMi(randevu, kullanici) && randevu.Durum == RandevuDurumu.Bekliyor);

        // Muayene notu: yalnızca randevunun kendi hekimi; randevu onaylanmış (ilk not) veya
        // tamamlanmış (notu düzeltme) olmalı ve randevu saati gelmiş olmalı.
        public static bool NotGirebilirMi(Randevu randevu, ClaimsPrincipal kullanici) =>
            kullanici.IsInRole(Roller.Veteriner) &&
            randevu.Veteriner?.KullaniciId == EvcilHayvanServisi.KullaniciId(kullanici) &&
            (randevu.Durum == RandevuDurumu.Onaylandi || randevu.Durum == RandevuDurumu.Tamamlandi) &&
            randevu.BaslangicZamani <= DateTime.Now;

        private static bool SahibiMi(Randevu randevu, ClaimsPrincipal kullanici) =>
            randevu.EvcilHayvan?.SahipId == EvcilHayvanServisi.KullaniciId(kullanici);

        // ---------------- Okuma ----------------

        // Filtreler isteğe bağlıdır (MVC listesi hiçbirini vermez, API sorgu parametrelerinden verir).
        // Her filtre, sorguya bir Where ekler; SQL ancak ToListAsync çağrılınca tek seferde çalışır.
        public Task<List<Randevu>> ListeleAsync(ClaimsPrincipal kullanici,
            RandevuDurumu? durum = null, DateOnly? baslangic = null, DateOnly? bitis = null)
        {
            var sorgu = GorulebilenRandevular(kullanici);   // önce yetki filtresi
            if (durum != null)
            {
                sorgu = sorgu.Where(r => r.Durum == durum);
            }
            if (baslangic != null)
            {
                var bas = baslangic.Value.ToDateTime(TimeOnly.MinValue);
                sorgu = sorgu.Where(r => r.BaslangicZamani >= bas);
            }
            if (bitis != null)
            {
                var son = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);   // bitiş günü dahil
                sorgu = sorgu.Where(r => r.BaslangicZamani < son);
            }

            return sorgu
                .Include(r => r.EvcilHayvan!).ThenInclude(h => h.Sahip)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .OrderByDescending(r => r.BaslangicZamani)
                .ToListAsync();
        }

        public Task<Randevu?> GetirAsync(int id, ClaimsPrincipal kullanici) =>
            GorulebilenRandevular(kullanici)
                .Include(r => r.EvcilHayvan!).ThenInclude(h => h.Sahip)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .FirstOrDefaultAsync(r => r.Id == id);

        // ---------------- Uygunluk (çakışma) kontrolü ----------------

        // Randevu alınabiliyorsa null, alınamıyorsa nedenini açıklayan mesaj döner.
        // haricRandevuId: düzenlemede randevunun kendisiyle çakışmasını saymamak için.
        public async Task<string?> UygunlukHatasiAsync(int veterinerId, int hizmetId, int evcilHayvanId,
            DateTime baslangic, int? haricRandevuId = null)
        {
            var hizmet = await context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
            {
                return "Hizmet bulunamadı.";
            }

            var veteriner = await context.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.MusaitlikSaatleri)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);
            if (veteriner == null)
            {
                return "Veteriner bulunamadı.";
            }

            // Kural 1: Hekim bu hizmeti veriyor olmalı.
            if (!veteriner.Hizmetler.Any(h => h.Id == hizmetId))
            {
                return $"{veteriner.AdSoyad} \"{hizmet.Ad}\" hizmetini vermiyor.";
            }

            // Kural 2: Geçmişe randevu alınamaz.
            if (baslangic <= DateTime.Now)
            {
                return "Geçmiş bir tarih veya saate randevu alınamaz.";
            }

            // Bitiş zamanı = başlangıç + hizmet süresi. Çakışma hesabı bu aralıkla yapılır.
            var bitis = baslangic.AddMinutes(hizmet.SureDakika);
            if (bitis.Date != baslangic.Date)
            {
                return "Randevu gece yarısını geçemez.";
            }

            // Kural 3: Randevunun tamamı hekimin o günkü müsaitlik aralıklarından birinin içinde olmalı.
            var gun = baslangic.DayOfWeek;
            var bas = TimeOnly.FromDateTime(baslangic);
            var bit = TimeOnly.FromDateTime(bitis);
            var gunlukMusaitlik = veteriner.MusaitlikSaatleri
                .Where(m => m.Gun == gun)
                .OrderBy(m => m.BaslangicSaati)
                .ToList();

            if (gunlukMusaitlik.Count == 0)
            {
                return $"{veteriner.AdSoyad} {Gunler.Ad(gun)} günleri çalışmıyor.";
            }
            if (!gunlukMusaitlik.Any(m => m.BaslangicSaati <= bas && bit <= m.BitisSaati))
            {
                var araliklar = string.Join(", ", gunlukMusaitlik.Select(m => $"{m.BaslangicSaati:HH:mm}-{m.BitisSaati:HH:mm}"));
                return $"Seçilen saat ({bas:HH:mm}-{bit:HH:mm}, {hizmet.SureDakika} dk) hekimin müsaitlik saatlerine sığmıyor. " +
                       $"{veteriner.AdSoyad} {Gunler.Ad(gun)} günü: {araliklar}.";
            }

            // Kural 4: Hekimin başka bir randevusuyla çakışmamalı.
            // İki aralık çakışır <=> (A başlangıcı < B bitişi) VE (B başlangıcı < A bitişi).
            // Mevcut randevunun bitişi = BaslangicZamani + SureDakika (SQL'de DATEADD'e çevrilir).
            // Reddedilen randevular saati meşgul etmez.
            int haric = haricRandevuId ?? 0;
            var hekimCakisma = await context.Randevular
                .Where(r => r.VeterinerId == veterinerId &&
                            r.Id != haric &&
                            r.Durum != RandevuDurumu.Reddedildi &&
                            r.BaslangicZamani < bitis &&
                            baslangic < r.BaslangicZamani.AddMinutes(r.SureDakika))
                .OrderBy(r => r.BaslangicZamani)
                .FirstOrDefaultAsync();
            if (hekimCakisma != null)
            {
                return $"{veteriner.AdSoyad} {hekimCakisma.BaslangicZamani:HH:mm}-" +
                       $"{hekimCakisma.BaslangicZamani.AddMinutes(hekimCakisma.SureDakika):HH:mm} arasında başka bir randevuda.";
            }

            // Kural 5: Aynı hayvanın aynı saatte başka bir randevusu olmamalı.
            bool hayvanCakisma = await context.Randevular
                .AnyAsync(r => r.EvcilHayvanId == evcilHayvanId &&
                               r.Id != haric &&
                               r.Durum != RandevuDurumu.Reddedildi &&
                               r.BaslangicZamani < bitis &&
                               baslangic < r.BaslangicZamani.AddMinutes(r.SureDakika));
            if (hayvanCakisma)
            {
                return "Hayvanınızın bu saatlerde başka bir randevusu var.";
            }

            return null;   // uygun
        }

        // ---------------- Uygun saatler (LINQ) ----------------

        // Boş saatler bu aralıklarla önerilir: 09:00, 09:15, 09:30 ...
        public const int SaatAdimiDakika = 15;

        // Belirli bir günde, bir hizmet için boş saati olan hekimler ve boş başlangıç saatleri.
        // Kurallar UygunlukHatasiAsync ile aynı: hekim hizmeti vermeli, randevu müsaitliğe sığmalı,
        // hekimin reddedilmemiş randevularıyla çakışmamalı, geçmişte olmamalı.
        // Hizmet yoksa null döner (API bunu 404 yapar).
        public async Task<UygunSaatlerDto?> UygunSaatlerAsync(int hizmetId, DateOnly tarih)
        {
            var hizmet = await context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
            {
                return null;
            }

            var gun = tarih.DayOfWeek;
            var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
            var gunSonu = gunBasi.AddDays(1);

            // 1. sorgu: bu hizmeti veren VE o gün çalışan hekimler (yalnızca o günün müsaitlikleriyle).
            var hekimler = await context.Veterinerler
                .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId) &&
                            v.MusaitlikSaatleri.Any(m => m.Gun == gun))
                .Include(v => v.MusaitlikSaatleri.Where(m => m.Gun == gun))
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();
            var hekimIdleri = hekimler.Select(v => v.Id).ToList();

            // 2. sorgu: bu hekimlerin o günkü dolu aralıkları (reddedilenler saati meşgul etmez).
            var doluAraliklar = await context.Randevular
                .Where(r => hekimIdleri.Contains(r.VeterinerId) &&
                            r.Durum != RandevuDurumu.Reddedildi &&
                            r.BaslangicZamani >= gunBasi && r.BaslangicZamani < gunSonu)
                .Select(r => new
                {
                    r.VeterinerId,
                    Baslangic = r.BaslangicZamani,
                    Bitis = r.BaslangicZamani.AddMinutes(r.SureDakika)
                })
                .ToListAsync();

            // Sonra bellekte: her müsaitlik aralığında 15 dakikalık adımlarla aday saatleri dene.
            var simdi = DateTime.Now;
            var uygunHekimler = new List<UygunHekimDto>();
            foreach (var hekim in hekimler)
            {
                var bosSaatler = new List<string>();
                foreach (var m in hekim.MusaitlikSaatleri.OrderBy(m => m.BaslangicSaati))
                {
                    var aralikSonu = tarih.ToDateTime(m.BitisSaati);
                    for (var bas = tarih.ToDateTime(m.BaslangicSaati);
                         bas.AddMinutes(hizmet.SureDakika) <= aralikSonu;    // hizmet süresi aralığa sığmalı
                         bas = bas.AddMinutes(SaatAdimiDakika))
                    {
                        var bit = bas.AddMinutes(hizmet.SureDakika);
                        bool dolu = doluAraliklar.Any(r => r.VeterinerId == hekim.Id &&
                                                           r.Baslangic < bit && bas < r.Bitis);   // aynı çakışma formülü
                        if (bas > simdi && !dolu)
                        {
                            bosSaatler.Add(bas.ToString("HH:mm"));
                        }
                    }
                }
                if (bosSaatler.Count > 0)
                {
                    uygunHekimler.Add(new UygunHekimDto(hekim.Id, hekim.AdSoyad, bosSaatler));
                }
            }

            return new UygunSaatlerDto(hizmet.Id, hizmet.Ad, hizmet.SureDakika, tarih, Gunler.Ad(gun), uygunHekimler);
        }

        // ---------------- Rapor (LINQ GroupBy) ----------------

        // Hizmet türüne göre randevu sayıları ve ciro. Tarihler isteğe bağlıdır (ikisi de dahil).
        // GroupBy + Count + Sum SQL'e çevrilir (GROUP BY, COUNT, SUM(CASE ...)); hesap veritabanında yapılır.
        public async Task<HizmetRaporuDto> HizmetRaporuAsync(DateOnly? baslangic, DateOnly? bitis)
        {
            var sorgu = context.Randevular.AsQueryable();
            if (baslangic != null)
            {
                var bas = baslangic.Value.ToDateTime(TimeOnly.MinValue);
                sorgu = sorgu.Where(r => r.BaslangicZamani >= bas);
            }
            if (bitis != null)
            {
                var son = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
                sorgu = sorgu.Where(r => r.BaslangicZamani < son);
            }

            var gruplar = await sorgu
                .GroupBy(r => new { r.HizmetId, r.Hizmet!.Ad })
                .Select(g => new
                {
                    g.Key.HizmetId,
                    g.Key.Ad,
                    Toplam = g.Count(),
                    Bekleyen = g.Count(r => r.Durum == RandevuDurumu.Bekliyor),
                    Onaylanan = g.Count(r => r.Durum == RandevuDurumu.Onaylandi),
                    Tamamlanan = g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                    Reddedilen = g.Count(r => r.Durum == RandevuDurumu.Reddedildi),
                    // Ciroya yalnızca onaylanan ve tamamlanan randevular katılır.
                    Ciro = g.Sum(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi
                        ? r.Ucret : 0m)
                })
                .OrderByDescending(x => x.Ciro).ThenBy(x => x.Ad)
                .ToListAsync();

            var satirlar = gruplar
                .Select(x => new HizmetRaporSatiriDto(x.HizmetId, x.Ad, x.Toplam, x.Bekleyen,
                    x.Onaylanan, x.Tamamlanan, x.Reddedilen, x.Ciro))
                .ToList();

            return new HizmetRaporuDto(baslangic, bitis, satirlar.Sum(s => s.RandevuSayisi), satirlar.Sum(s => s.Ciro), satirlar);
        }

        // ---------------- Yazma ----------------

        // Aynı anda gelen iki istek (ör. "Kaydet"e çift tıklama) çakışma kontrolünü birlikte geçip
        // aynı saate iki randevu yazabilir: ikisi de kontrol ettiğinde henüz diğeri kaydedilmemiştir.
        // Bu kilit "kontrol et + kaydet" adımını sırayla yaptırır; ikinci istek, birincinin kaydını görür.
        // static: her istek yeni bir RandevuServisi nesnesi alır, kilit hepsinde ortak olmalı.
        // (Uygulama tek sunucuda çalıştığı için bu yeterli.)
        private static readonly SemaphoreSlim kayitKilidi = new(1, 1);

        // Yeni randevu: hayvan sahibine ait olmalı, saat uygun olmalı. Her zaman "Bekliyor" olarak oluşur.
        public async Task<RandevuSonucu> OlusturAsync(int evcilHayvanId, int hizmetId, int veterinerId,
            DateTime baslangic, ClaimsPrincipal kullanici)
        {
            var kullaniciId = EvcilHayvanServisi.KullaniciId(kullanici);
            bool hayvanBenim = await context.EvcilHayvanlar
                .AnyAsync(h => h.Id == evcilHayvanId && h.SahipId == kullaniciId);
            if (!hayvanBenim)
            {
                return RandevuSonucu.Hatali("Evcil hayvan bulunamadı.");
            }

            await kayitKilidi.WaitAsync();   // sıra bekle
            try
            {
                var hata = await UygunlukHatasiAsync(veterinerId, hizmetId, evcilHayvanId, baslangic);
                if (hata != null)
                {
                    return RandevuSonucu.Hatali(hata);
                }

                var hizmet = (await context.Hizmetler.FindAsync(hizmetId))!;
                var randevu = new Randevu
                {
                    EvcilHayvanId = evcilHayvanId,
                    HizmetId = hizmetId,
                    VeterinerId = veterinerId,
                    BaslangicZamani = baslangic,
                    SureDakika = hizmet.SureDakika,   // hizmetten kopyalanır
                    Ucret = hizmet.Ucret,             // hizmetten kopyalanır
                    Durum = RandevuDurumu.Bekliyor,
                    OlusturulmaTarihi = DateTime.Now
                };
                context.Randevular.Add(randevu);
                await context.SaveChangesAsync();
                return RandevuSonucu.Tamam(randevu);
            }
            finally
            {
                kayitKilidi.Release();   // hata olsa bile kilidi bırak, yoksa sonraki istekler sonsuza dek bekler
            }
        }

        // Bekleyen randevunun hizmetini, hekimini veya saatini değiştirir (hayvanı değişmez).
        public async Task<RandevuSonucu> GuncelleAsync(int id, int hizmetId, int veterinerId,
            DateTime baslangic, ClaimsPrincipal kullanici)
        {
            var randevu = await GetirAsync(id, kullanici);
            if (randevu == null)
            {
                return RandevuSonucu.Yok();
            }
            if (!DuzenleyebilirMi(randevu, kullanici))
            {
                return RandevuSonucu.Hatali("Yalnızca onay bekleyen randevular değiştirilebilir.");
            }

            await kayitKilidi.WaitAsync();   // saat değişikliği de yeni randevuyla aynı çakışma riskini taşır
            try
            {
                var hata = await UygunlukHatasiAsync(veterinerId, hizmetId, randevu.EvcilHayvanId, baslangic, haricRandevuId: id);
                if (hata != null)
                {
                    return RandevuSonucu.Hatali(hata);
                }

                var hizmet = (await context.Hizmetler.FindAsync(hizmetId))!;
                randevu.HizmetId = hizmetId;
                randevu.VeterinerId = veterinerId;
                randevu.BaslangicZamani = baslangic;
                randevu.SureDakika = hizmet.SureDakika;
                randevu.Ucret = hizmet.Ucret;
                await context.SaveChangesAsync();
                return RandevuSonucu.Tamam(randevu);
            }
            finally
            {
                kayitKilidi.Release();
            }
        }

        // Onay veya ret. Yalnızca "Bekliyor" durumundaki randevuda yapılabilir.
        // Not: Onayda tekrar çakışma kontrolüne gerek yok; çünkü "Bekliyor" randevular da
        // saati meşgul sayıldığı için aynı saate ikinci bir randevu zaten oluşturulamaz.
        public async Task<RandevuSonucu> DurumDegistirAsync(int id, RandevuDurumu yeniDurum, ClaimsPrincipal kullanici)
        {
            if (yeniDurum != RandevuDurumu.Onaylandi && yeniDurum != RandevuDurumu.Reddedildi)
            {
                return RandevuSonucu.Hatali("Geçersiz durum.");
            }

            var randevu = await GetirAsync(id, kullanici);
            if (randevu == null)
            {
                return RandevuSonucu.Yok();
            }
            if (!OnaylayabilirMi(randevu, kullanici))
            {
                return RandevuSonucu.Hatali("Bu randevuyu onaylama/reddetme yetkiniz yok.");
            }
            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                return RandevuSonucu.Hatali("Yalnızca onay bekleyen randevular onaylanabilir veya reddedilebilir.");
            }

            randevu.Durum = yeniDurum;
            await context.SaveChangesAsync();
            return RandevuSonucu.Tamam(randevu);
        }

        // Hekim muayene notunu girer ve randevu "Tamamlandı" olur.
        // Tamamlanmış randevuda aynı işlem yalnızca notu günceller.
        public async Task<RandevuSonucu> MuayeneNotuKaydetAsync(int id, string muayeneNotu, ClaimsPrincipal kullanici)
        {
            var randevu = await GetirAsync(id, kullanici);
            if (randevu == null)
            {
                return RandevuSonucu.Yok();
            }
            // NotGirebilirMi'deki üç koşulu tek tek kontrol edip nedenini söylüyoruz.
            if (!kullanici.IsInRole(Roller.Veteriner) ||
                randevu.Veteriner?.KullaniciId != EvcilHayvanServisi.KullaniciId(kullanici))
            {
                return RandevuSonucu.Hatali("Muayene notunu yalnızca randevunun hekimi girebilir.");
            }
            if (randevu.Durum != RandevuDurumu.Onaylandi && randevu.Durum != RandevuDurumu.Tamamlandi)
            {
                return RandevuSonucu.Hatali("Muayene notu yalnızca onaylanmış randevulara girilebilir.");
            }
            if (randevu.BaslangicZamani > DateTime.Now)
            {
                return RandevuSonucu.Hatali("Randevu saati gelmeden muayene tamamlanamaz.");
            }

            randevu.MuayeneNotu = muayeneNotu.Trim();
            randevu.Durum = RandevuDurumu.Tamamlandi;
            await context.SaveChangesAsync();
            return RandevuSonucu.Tamam(randevu);
        }

        public async Task<RandevuSonucu> SilAsync(int id, ClaimsPrincipal kullanici)
        {
            var randevu = await GetirAsync(id, kullanici);
            if (randevu == null)
            {
                return RandevuSonucu.Yok();
            }
            if (!SilebilirMi(randevu, kullanici))
            {
                return RandevuSonucu.Hatali("Onaylanmış veya sonuçlanmış randevuyu yalnızca Admin silebilir.");
            }

            context.Randevular.Remove(randevu);
            await context.SaveChangesAsync();
            return RandevuSonucu.Tamam(randevu);
        }
    }
}
