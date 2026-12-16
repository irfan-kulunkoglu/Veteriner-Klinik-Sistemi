using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services
{
    // Evcil hayvanlarla ilgili iş kuralları ve YETKİ kuralları burada, tek yerde.
    // MVC controller'ı, ileride REST API ve MCP araçları da bu sınıfı kullanacak;
    // böylece "kim hangi hayvanı görebilir" kuralı üç yerde ayrı ayrı yazılmaz.
    //
    // Kurallar:
    //  - Üye yalnızca KENDİ hayvanlarını görür ve değiştirir.
    //  - Admin ve Veteriner (klinik personeli) tüm hayvanları görür.
    //  - Hayvanı değiştirmeyi/silmeyi sahibi ve Admin yapabilir.
    public class EvcilHayvanServisi(ApplicationDbContext context)
    {
        // Giriş yapmış kullanıcının Id'si. Identity bunu giriş çerezindeki NameIdentifier claim'inde tutar.
        public static string? KullaniciId(ClaimsPrincipal kullanici) =>
            kullanici.FindFirstValue(ClaimTypes.NameIdentifier);

        public static bool PersonelMi(ClaimsPrincipal kullanici) =>
            kullanici.IsInRole(Roller.Admin) || kullanici.IsInRole(Roller.Veteriner);

        public static bool DuzenleyebilirMi(EvcilHayvan hayvan, ClaimsPrincipal kullanici) =>
            kullanici.IsInRole(Roller.Admin) || hayvan.SahipId == KullaniciId(kullanici);

        // SAHİPLİK KONTROLÜNÜN KALBİ: Her sorgu bu metottan başlar.
        // Üye için sorguya "WHERE SahipId = benim Id'm" eklenir. Böylece adres çubuğunda
        // id değiştirilse bile başka üyenin hayvanı veritabanından hiç gelmez.
        public IQueryable<EvcilHayvan> GorulebilenHayvanlar(ClaimsPrincipal kullanici)
        {
            var sorgu = context.EvcilHayvanlar.AsQueryable();
            if (PersonelMi(kullanici))
            {
                return sorgu;
            }
            var id = KullaniciId(kullanici);
            return sorgu.Where(h => h.SahipId == id);
        }

        public Task<List<EvcilHayvan>> ListeleAsync(ClaimsPrincipal kullanici) =>
            GorulebilenHayvanlar(kullanici)
                .Include(h => h.Sahip)
                .OrderBy(h => h.Ad)
                .ToListAsync();

        // Hayvan yoksa VEYA kullanıcının görme yetkisi yoksa null döner.
        // İkisini ayırt etmiyoruz: "böyle bir kayıt var ama sizin değil" bilgisi de verilmemeli.
        public Task<EvcilHayvan?> GetirAsync(int id, ClaimsPrincipal kullanici) =>
            GorulebilenHayvanlar(kullanici)
                .Include(h => h.Sahip)
                .Include(h => h.AsiKayitlari)
                // Muayene geçmişi için: yalnızca tamamlanmış randevular, hizmet ve hekimiyle.
                .Include(h => h.Randevular.Where(r => r.Durum == RandevuDurumu.Tamamlandi)).ThenInclude(r => r.Hizmet)
                .Include(h => h.Randevular).ThenInclude(r => r.Veteriner)
                .FirstOrDefaultAsync(h => h.Id == id);

        // Ada göre arama (MCP araçları için: kullanıcı "Pamuk" der, Id bilmez).
        // Yine GorulebilenHayvanlar'dan başlar: üye başka üyenin aynı adlı hayvanını bulamaz.
        // Personel için aynı adlı birden fazla hayvan dönebilir.
        public Task<List<EvcilHayvan>> AdaGoreBulAsync(string ad, ClaimsPrincipal kullanici)
        {
            var aranan = ad.Trim();
            return GorulebilenHayvanlar(kullanici)
                .Where(h => h.Ad == aranan)   // SQL Server karşılaştırması büyük/küçük harfe duyarsız
                .Include(h => h.Sahip)
                .Include(h => h.AsiKayitlari)
                .OrderBy(h => h.Id)
                .ToListAsync();
        }

        // Yeni hayvanın sahibi her zaman giriş yapan kullanıcıdır (formdan alınmaz).
        public async Task EkleAsync(EvcilHayvan hayvan, ClaimsPrincipal kullanici)
        {
            hayvan.SahipId = KullaniciId(kullanici)
                ?? throw new InvalidOperationException("Giriş yapmış kullanıcı bulunamadı.");
            context.EvcilHayvanlar.Add(hayvan);
            await context.SaveChangesAsync();
        }

        // GetirAsync ile alınıp üzerinde değişiklik yapılmış hayvanı kaydeder.
        // (EF Core, yüklediği nesnedeki değişiklikleri kendisi izler.)
        public Task KaydetAsync() => context.SaveChangesAsync();

        public Task<bool> RandevusuVarMiAsync(int hayvanId) =>
            context.Randevular.AnyAsync(r => r.EvcilHayvanId == hayvanId);

        // Hayvan silinince aşı kayıtları da silinir (cascade).
        public async Task SilAsync(EvcilHayvan hayvan)
        {
            context.EvcilHayvanlar.Remove(hayvan);
            await context.SaveChangesAsync();
        }
    }
}
