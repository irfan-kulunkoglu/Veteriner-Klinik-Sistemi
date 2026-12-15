using System.ComponentModel;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Mcp
{
    // MCP (Model Context Protocol) araçları: bir yapay zekâ istemcisinin (ör. Claude, MCP Inspector)
    // çağırabileceği fonksiyonlar. Her [McpServerTool] metodu bir araçtır.
    //  - [Description] metinleri yapay zekâya gösterilir; aracı ne zaman ve nasıl kullanacağını buradan anlar.
    //  - Metot parametreleri, yapay zekânın gönderdiği argümanlardır (JSON'dan okunur).
    //  - Dönen nesne JSON'a çevrilip istemciye gönderilir.
    //  - McpException fırlatılırsa mesajı istemciye hata olarak AYNEN gider (çakışma nedeni gibi).
    //
    // İŞ KURALLARI BURADA YOK: araçlar MVC sayfalarının ve REST API'nin kullandığı servisleri çağırır.
    // Sınıfın bir örneği her araç çağrısında yeniden oluşturulur; servisler constructor'dan (DI) gelir.
    [McpServerToolType]
    public class KlinikAraclari(
        RandevuServisi randevuServisi,
        AsiServisi asiServisi,
        EvcilHayvanServisi hayvanServisi,
        ApplicationDbContext context,
        IHttpContextAccessor httpContextAccessor)
    {
        // Aracı çağıran kullanıcı: /mcp ucu yalnızca geçerli bir erişim anahtarıyla açılır (Program.cs);
        // anahtarın içindeki kullanıcı Id'si ve roller burada ClaimsPrincipal olarak gelir.
        private ClaimsPrincipal Kullanici =>
            httpContextAccessor.HttpContext?.User ?? throw new McpException("Kullanıcı bilgisi alınamadı.");

        [McpServerTool(Name = "hizmetleri_listele", ReadOnly = true)]
        [Description("Klinikteki hizmetleri Id, ad, süre (dakika) ve ücretleriyle listeler. " +
                     "Diğer araçlarda gereken hizmetId değerini bulmak için kullanın.")]
        public async Task<List<HizmetOzetDto>> HizmetleriListele()
        {
            return await context.Hizmetler
                .OrderBy(h => h.Ad)
                .Select(h => new HizmetOzetDto(h.Id, h.Ad, h.SureDakika, h.Ucret))
                .ToListAsync();
        }

        [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
        [Description("Belirli bir günde, bir hizmet için boş saati olan veterinerleri ve boş başlangıç saatlerini döndürür. " +
                     "Hizmet süresi, hekimin çalışma saatleri ve mevcut randevular hesaba katılır.")]
        public async Task<UygunSaatlerDto> UygunSaatler(
            [Description("Hizmetin Id'si (hizmetleri_listele aracından).")] int hizmetId,
            [Description("Gün, yyyy-MM-dd biçiminde (ör. 2026-12-21).")] DateOnly tarih)
        {
            var sonuc = await randevuServisi.UygunSaatlerAsync(hizmetId, tarih);
            return sonuc ?? throw new McpException($"{hizmetId} Id'li hizmet bulunamadı. hizmetleri_listele aracıyla geçerli Id'leri görebilirsiniz.");
        }

        [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
        [Description("Adı verilen evcil hayvanın aşı geçmişini ve yaklaşan / geciken dozlarını döndürür. " +
                     "Üye yalnızca kendi hayvanlarını, klinik personeli tüm hayvanları görür.")]
        public async Task<List<AsiTakvimiDto>> AsiTakvimi(
            [Description("Evcil hayvanın adı (ör. Pamuk).")] string hayvanAdi)
        {
            var takvimler = await asiServisi.TakvimAsync(hayvanAdi, Kullanici);
            if (takvimler.Count == 0)
            {
                throw new McpException($"\"{hayvanAdi}\" adlı bir evcil hayvanınız bulunamadı.");
            }
            return takvimler;
        }

        [McpServerTool(Name = "randevu_olustur", ReadOnly = false, Destructive = false)]
        [Description("Üyenin evcil hayvanı için randevu talebi oluşturur. Randevu \"Bekliyor\" durumunda oluşur; " +
                     "veteriner veya admin onaylar. Saat uygun değilse (çakışma, çalışma saati dışı vb.) nedenini açıklayan bir hata döner. " +
                     "Önce uygun_saatler aracıyla boş bir saat seçilmesi önerilir.")]
        public async Task<RandevuDto> RandevuOlustur(
            [Description("Üyenin evcil hayvanının adı (ör. Pamuk).")] string hayvanAdi,
            [Description("Hizmetin Id'si.")] int hizmetId,
            [Description("Veterinerin Id'si (uygun_saatler sonucundaki veterinerId).")] int veterinerId,
            [Description("Randevu başlangıcı, yyyy-MM-ddTHH:mm biçiminde (ör. 2026-12-21T10:00).")] DateTime baslangic)
        {
            var kullanici = Kullanici;
            if (!kullanici.IsInRole(Roller.Uye))
            {
                throw new McpException("Randevuyu yalnızca üye hesapları kendi hayvanları için alabilir.");
            }

            // Hayvanı adından bul (yalnızca kullanıcının kendi hayvanları arasında).
            var hayvanlar = await hayvanServisi.AdaGoreBulAsync(hayvanAdi, kullanici);
            if (hayvanlar.Count == 0)
            {
                var tumu = await hayvanServisi.ListeleAsync(kullanici);
                var adlar = tumu.Count == 0 ? "kayıtlı hayvanınız yok" : "hayvanlarınız: " + string.Join(", ", tumu.Select(h => h.Ad));
                throw new McpException($"\"{hayvanAdi}\" adlı bir evcil hayvanınız bulunamadı ({adlar}).");
            }
            if (hayvanlar.Count > 1)
            {
                throw new McpException($"\"{hayvanAdi}\" adında birden fazla hayvanınız var; lütfen sitede randevu alın.");
            }

            // Çakışma ve müsaitlik kontrolü dahil bütün kurallar serviste (MVC ve API ile aynı kod).
            var sonuc = await randevuServisi.OlusturAsync(hayvanlar[0].Id, hizmetId, veterinerId, baslangic, kullanici);
            if (!sonuc.Basarili)
            {
                throw new McpException("Randevu oluşturulamadı: " + sonuc.Hata);
            }

            var randevu = await randevuServisi.GetirAsync(sonuc.Randevu!.Id, kullanici);
            return RandevuDto.Donustur(randevu!);
        }
    }
}
