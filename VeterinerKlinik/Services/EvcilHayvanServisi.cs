using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services
{
    public class EvcilHayvanServisi(ApplicationDbContext context)
    {
        public static string? KullaniciId(ClaimsPrincipal kullanici) =>
            kullanici.FindFirstValue(ClaimTypes.NameIdentifier);

        public static bool PersonelMi(ClaimsPrincipal kullanici) =>
            kullanici.IsInRole(Roller.Admin) || kullanici.IsInRole(Roller.Veteriner);

        public static bool DuzenleyebilirMi(EvcilHayvan hayvan, ClaimsPrincipal kullanici) =>
            kullanici.IsInRole(Roller.Admin) || hayvan.SahipId == KullaniciId(kullanici);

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

        public Task<EvcilHayvan?> GetirAsync(int id, ClaimsPrincipal kullanici) =>
            GorulebilenHayvanlar(kullanici)
                .Include(h => h.Sahip)
                .Include(h => h.AsiKayitlari)
                .Include(h => h.Randevular.Where(r => r.Durum == RandevuDurumu.Tamamlandi)).ThenInclude(r => r.Hizmet)
                .Include(h => h.Randevular).ThenInclude(r => r.Veteriner)
                .FirstOrDefaultAsync(h => h.Id == id);

        public Task<List<EvcilHayvan>> AdaGoreBulAsync(string ad, ClaimsPrincipal kullanici)
        {
            var aranan = ad.Trim();
            return GorulebilenHayvanlar(kullanici)
                .Where(h => h.Ad == aranan)
                .Include(h => h.Sahip)
                .Include(h => h.AsiKayitlari)
                .OrderBy(h => h.Id)
                .ToListAsync();
        }

        public async Task EkleAsync(EvcilHayvan hayvan, ClaimsPrincipal kullanici)
        {
            hayvan.SahipId = KullaniciId(kullanici)
                ?? throw new InvalidOperationException("Giriş yapmış kullanıcı bulunamadı.");
            context.EvcilHayvanlar.Add(hayvan);
            await context.SaveChangesAsync();
        }

        public Task KaydetAsync() => context.SaveChangesAsync();

        public Task<bool> RandevusuVarMiAsync(int hayvanId) =>
            context.Randevular.AnyAsync(r => r.EvcilHayvanId == hayvanId);

        public async Task SilAsync(EvcilHayvan hayvan)
        {
            context.EvcilHayvanlar.Remove(hayvan);
            await context.SaveChangesAsync();
        }
    }
}
