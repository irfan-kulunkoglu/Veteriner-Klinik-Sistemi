using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services
{
    public class AsiServisi(ApplicationDbContext context, EvcilHayvanServisi hayvanServisi)
    {
        public const int YaklasiyorGunSiniri = 30;
        public const string Gecikti = "Gecikti";
        public const string Yaklasiyor = "Yaklaşıyor";
        public const string Planlandi = "Planlandı";

        public static bool DuzenleyebilirMi(ClaimsPrincipal kullanici) =>
            EvcilHayvanServisi.PersonelMi(kullanici);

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

        public async Task<AsiTakvimiDto?> TakvimAsync(int hayvanId, ClaimsPrincipal kullanici)
        {
            var hayvan = await hayvanServisi.GetirAsync(hayvanId, kullanici);
            return hayvan == null ? null : TakvimOlustur(hayvan);
        }

        public async Task<List<AsiTakvimiDto>> TakvimAsync(string hayvanAdi, ClaimsPrincipal kullanici)
        {
            var hayvanlar = await hayvanServisi.AdaGoreBulAsync(hayvanAdi, kullanici);
            return hayvanlar.Select(TakvimOlustur).ToList();
        }

        private static AsiTakvimiDto TakvimOlustur(EvcilHayvan hayvan)
        {
            var bugun = DateOnly.FromDateTime(DateTime.Today);

            var gecmis = hayvan.AsiKayitlari
                .OrderByDescending(a => a.YapildigiTarih)
                .Select(a => new AsiDto(a.Id, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi))
                .ToList();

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
