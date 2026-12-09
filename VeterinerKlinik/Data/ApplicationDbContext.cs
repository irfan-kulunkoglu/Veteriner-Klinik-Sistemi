using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data
{
    // Veritabanıyla konuşan sınıf. IdentityDbContext'ten türediği için kullanıcı, rol vb.
    // Identity tabloları (AspNetUsers, AspNetRoles...) zaten içinde geliyor; biz kendi tablolarımızı ekliyoruz.
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
    {
        // Her DbSet veritabanında bir tabloya karşılık gelir.
        public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
        public DbSet<CalismaSaati> CalismaSaatleri => Set<CalismaSaati>();
        public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
        public DbSet<VeterinerMusaitlik> VeterinerMusaitlikleri => Set<VeterinerMusaitlik>();
        public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
        public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
        public DbSet<Randevu> Randevular => Set<Randevu>();

        // Attribute'larla ifade edilemeyen ayarlar burada (Fluent API) yapılır.
        protected override void OnModelCreating(ModelBuilder builder)
        {
            // Identity tablolarının ayarları için önce temel sınıfın metodu çağrılmalı.
            base.OnModelCreating(builder);

            // --- Evcil hayvan ---
            // Üye hesabı silinirse hayvanları da silinir (onlara bağlı aşı ve randevularla birlikte).
            builder.Entity<EvcilHayvan>()
                .HasOne(h => h.Sahip)
                .WithMany()
                .HasForeignKey(h => h.SahipId)
                .OnDelete(DeleteBehavior.Cascade);

            // Hayvan silinirse aşı kayıtları da silinir; sahipsiz aşı kaydının anlamı yok.
            builder.Entity<AsiKaydi>()
                .HasOne(a => a.EvcilHayvan)
                .WithMany(h => h.AsiKayitlari)
                .HasForeignKey(a => a.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Cascade);

            // --- Veteriner ---
            // Hekimin giriş hesabı silinirse hekim kaydı kalır, sadece hesap bağlantısı boşaltılır.
            // Bir hesap en fazla bir hekime bağlanabilir (benzersiz indeks).
            builder.Entity<Veteriner>()
                .HasOne(v => v.Kullanici)
                .WithMany()
                .HasForeignKey(v => v.KullaniciId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<Veteriner>()
                .HasIndex(v => v.KullaniciId)
                .IsUnique();

            // Hekim silinirse müsaitlik saatleri de silinir.
            builder.Entity<VeterinerMusaitlik>()
                .HasOne(m => m.Veteriner)
                .WithMany(v => v.MusaitlikSaatleri)
                .HasForeignKey(m => m.VeterinerId)
                .OnDelete(DeleteBehavior.Cascade);

            // Veteriner <-> Hizmet çoka-çok ilişkisi. EF Core ara tabloyu (HizmetVeteriner) kendisi oluşturur.
            builder.Entity<Veteriner>()
                .HasMany(v => v.Hizmetler)
                .WithMany(h => h.Veterinerler);

            // --- Randevu ---
            // Hayvan silinirse randevuları da silinir.
            builder.Entity<Randevu>()
                .HasOne(r => r.EvcilHayvan)
                .WithMany(h => h.Randevular)
                .HasForeignKey(r => r.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Cascade);

            // Randevusu olan hekim veya hizmet SİLİNEMEZ (Restrict).
            // 1) Geçmiş randevu kayıtları kaybolmasın (ciro raporu bunlara dayanıyor).
            // 2) SQL Server, bir tabloya birden fazla zincirle otomatik silme (cascade) ulaşmasına izin vermez:
            //    Kullanıcı -> Hayvan -> Randevu zinciri zaten cascade.
            builder.Entity<Randevu>()
                .HasOne(r => r.Veteriner)
                .WithMany(v => v.Randevular)
                .HasForeignKey(r => r.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Randevu>()
                .HasOne(r => r.Hizmet)
                .WithMany()
                .HasForeignKey(r => r.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);

            // --- Çalışma saatleri ---
            // Her gün için en fazla bir kayıt olabilir.
            builder.Entity<CalismaSaati>()
                .HasIndex(c => c.Gun)
                .IsUnique();
        }
    }
}
