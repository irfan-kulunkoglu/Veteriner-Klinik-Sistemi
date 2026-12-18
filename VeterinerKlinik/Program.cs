using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Helpers;
using VeterinerKlinik.Mcp;
using VeterinerKlinik.Services;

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
    .AddErrorDescriber<TurkceIdentityHatalari>()   // Identity hata mesajları Türkçe (Helpers/TurkceIdentityHatalari.cs)
    .AddEntityFrameworkStores<ApplicationDbContext>();

// Giriş çerezi ayarı: Girişsiz/yetkisiz bir istek normalde giriş sayfasına YÖNLENDİRİLİR (302).
// Bu bir tarayıcı için doğru, ama REST API'yi çağıran bir program HTML giriş sayfası beklemez.
// Bu yüzden /api ile başlayan adreslerde yönlendirme yerine durum kodu döndürüyoruz:
//   401 Unauthorized = giriş yapılmamış,  403 Forbidden = giriş var ama rol yetmiyor.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        }
        else
        {
            context.Response.Redirect(context.RedirectUri);
        }
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        }
        else
        {
            context.Response.Redirect(context.RedirectUri);
        }
        return Task.CompletedTask;
    };
});

// Çerez taşıyamayan program istemcileri (MCP istemcisi) için ikinci bir kimlik doğrulama şeması:
// "Bearer" erişim anahtarı. Anahtar POST /api/giris ile alınır ve 1 saat geçerlidir.
// Anahtar, ASP.NET Core'un Data Protection sistemiyle şifrelenir; depoya gizli anahtar girmez.
builder.Services.AddAuthentication()
    .AddBearerToken(IdentityConstants.BearerScheme);

builder.Services.AddControllersWithViews(options =>
{
    // Sayı alanına sayı olmayan bir şey yazıldığında gösterilen hazır mesaj İngilizce;
    // Türkçesini veriyoruz (hem sunucu hem tarayıcı doğrulaması bu mesajı kullanır).
    options.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(
        alan => $"{alan} alanına geçerli bir sayı girin (ondalık için virgül kullanın).");
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor(
        (deger, alan) => $"\"{deger}\" değeri {alan} alanı için geçerli değil.");
    // Tarih gibi boş bırakılamayan bir alan boş gönderildiğinde.
    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(
        deger => "Bu alan boş bırakılamaz.");
});

// Servis katmanı: iş ve yetki kuralları. Scoped = her HTTP isteği için bir nesne
// (içinde kullandıkları DbContext de scoped olduğu için).
builder.Services.AddScoped<EvcilHayvanServisi>();
builder.Services.AddScoped<AsiServisi>();
builder.Services.AddScoped<RandevuServisi>();

// MCP sunucusu: aynı web uygulamasının içinde, HTTP üzerinden (/mcp) çalışır.
// Araçlar Mcp/KlinikAraclari.cs'te ve yukarıdaki servisleri kullanır.
// HttpContextAccessor: araçlar, çağıran kullanıcıyı (HttpContext.User) buradan okur.
builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<KlinikAraclari>();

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

// Uygulamanın dili ve sayı/tarih biçimi her bilgisayarda Türkçe olsun.
// Böylece formda "150,50" yazılan ücret doğru okunur, gün adları "Pazartesi" diye görünür,
// ücretler "₺150,50" biçiminde yazılır. (Ayarlanmazsa sunucunun Windows diline göre değişirdi.)
var turkce = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(turkce),
    SupportedCultures = [turkce],
    SupportedUICultures = [turkce]
});

app.UseRouting();

app.UseAuthentication();   // "Bu istek kimden geliyor?" (giriş çerezini okur)
app.UseAuthorization();    // "Bu kişinin buraya girme yetkisi var mı?" ([Authorize] kontrolü)

// MapStaticAssets yalnızca derleme anında wwwroot'ta bulunan dosyaları sunar.
// Kullanıcıların sonradan yüklediği hayvan fotoğrafları için UseStaticFiles da gerekli.
app.UseStaticFiles();
app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

// MCP ucu: yalnızca geçerli bir "Bearer" erişim anahtarıyla açılır. Anahtarsız istek 401 alır.
// Site çerezi burada kabul edilmez (AuthenticationSchemes yalnızca Bearer).
app.MapMcp("/mcp")
   .RequireAuthorization(new AuthorizeAttribute { AuthenticationSchemes = IdentityConstants.BearerScheme });

app.Run();
