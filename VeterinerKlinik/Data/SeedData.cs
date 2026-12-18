using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinik.Data
{
    public static class SeedData
    {
        private const string AdminEmail = "b241210107@sakarya.edu.tr";
        private const string AdminSifre = "sau";

        public static async Task OlusturAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

            await context.Database.MigrateAsync();

            string[] roller = [Roller.Admin, Roller.Veteriner, Roller.Uye];
            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    await roleManager.CreateAsync(new IdentityRole(rol));
                }
            }

            var admin = await userManager.FindByEmailAsync(AdminEmail);
            if (admin == null)
            {
                admin = new IdentityUser
                {
                    UserName = AdminEmail,
                    Email = AdminEmail,
                    EmailConfirmed = true
                };

                var sonuc = await userManager.CreateAsync(admin, AdminSifre);
                if (!sonuc.Succeeded)
                {
                    var hatalar = string.Join(", ", sonuc.Errors.Select(e => e.Description));
                    throw new InvalidOperationException("Admin hesabı oluşturulamadı: " + hatalar);
                }
            }

            if (!await userManager.IsInRoleAsync(admin, Roller.Admin))
            {
                await userManager.AddToRoleAsync(admin, Roller.Admin);
            }
        }
    }
}
