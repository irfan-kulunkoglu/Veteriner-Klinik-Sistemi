using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
    {
        // E-posta gönderme altyapısı olmadığı için hesap onayı istenmiyor; üye olan hemen giriş yapabilir.
        options.SignIn.RequireConfirmedAccount = false;

        // Ödevde admin şifresi "sau" olarak istendiği için varsayılan parola kuralları gevşetildi:
        // en az 3 karakter yeterli; rakam, büyük/küçük harf ve özel karakter zorunlu değil.
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 1;
    })
    .AddRoles<IdentityRole>()   // Rol desteğini açar (AspNetRoles tablosu, RoleManager, [Authorize(Roles=...)])
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Uygulama açılırken rolleri ve admin hesabını oluştur (zaten varsa bir şey yapmaz).
await SeedData.OlusturAsync(app.Services);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();   // "Bu istek kimden geliyor?" (giriş çerezini okur)
app.UseAuthorization();    // "Bu kişinin buraya girme yetkisi var mı?" ([Authorize] kontrolü)

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
