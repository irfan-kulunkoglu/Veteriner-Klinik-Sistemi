using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinik.Data
{
    // Uygulama ilk açıldığında olması gereken verileri (roller ve admin hesabı) oluşturur.
    // Her açılışta çalışır ama önce "zaten var mı?" diye baktığı için aynı kaydı iki kez eklemez.
    public static class SeedData
    {
        // Ödev metninde istenen admin bilgileri.
        private const string AdminEmail = "b241210107@sakarya.edu.tr";
        private const string AdminSifre = "sau";

        public static async Task OlusturAsync(IServiceProvider services)
        {
            // DbContext, UserManager ve RoleManager "scoped" servislerdir: normalde her HTTP isteği için
            // bir tane oluşturulur. Uygulama açılırken henüz istek olmadığı için kapsamı (scope) elle açıyoruz.
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

            // Uygulanmamış migration varsa uygular. Böylece projeyi indiren biri
            // Update-Database çalıştırmadan da uygulamayı açabilir.
            await context.Database.MigrateAsync();

            // 1) Roller
            string[] roller = [Roller.Admin, Roller.Veteriner, Roller.Uye];
            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    await roleManager.CreateAsync(new IdentityRole(rol));
                }
            }

            // 2) Admin hesabı
            var admin = await userManager.FindByEmailAsync(AdminEmail);
            if (admin == null)
            {
                // Giriş sayfası kullanıcı adı alanına e-postayı yazdığı için UserName = e-posta olmalı.
                admin = new IdentityUser
                {
                    UserName = AdminEmail,
                    Email = AdminEmail,
                    EmailConfirmed = true
                };

                // CreateAsync parolayı düz metin değil, hash'lenmiş olarak kaydeder.
                var sonuc = await userManager.CreateAsync(admin, AdminSifre);
                if (!sonuc.Succeeded)
                {
                    var hatalar = string.Join(", ", sonuc.Errors.Select(e => e.Description));
                    throw new InvalidOperationException("Admin hesabı oluşturulamadı: " + hatalar);
                }
            }

            // 3) Admin'i Admin rolüne ekle
            if (!await userManager.IsInRoleAsync(admin, Roller.Admin))
            {
                await userManager.AddToRoleAsync(admin, Roller.Admin);
            }
        }
    }
}
