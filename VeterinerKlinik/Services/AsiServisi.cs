using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services
{
    // Aşı kayıtlarıyla ilgili iş ve yetki kuralları.
    //  - Aşı kaydını görme: hayvanı görebilen herkes (sahibi, Admin, Veteriner).
    //  - Aşı kaydı ekleme/düzenleme/silme: yalnızca klinik personeli (Admin, Veteriner).
    // İleride "aşı takvimi" sorgusu da (REST API ve MCP için) buraya eklenecek.
    public class AsiServisi(ApplicationDbContext context)
    {
        public static bool DuzenleyebilirMi(ClaimsPrincipal kullanici) =>
            EvcilHayvanServisi.PersonelMi(kullanici);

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
