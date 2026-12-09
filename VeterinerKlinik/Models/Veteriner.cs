using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinik.Models
{
    // Klinikte çalışan veteriner hekim.
    public class Veteriner
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad soyad zorunludur.")]
        [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        // Uzmanlık alanları virgülle ayrılmış metin olarak tutulur (ör. "Küçük hayvan, Cerrahi").
        // Bunlara göre filtreleme yapılmadığı için ayrı bir tablo açılmadı.
        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(200, ErrorMessage = "Uzmanlık alanları en fazla 200 karakter olabilir.")]
        [Display(Name = "Uzmanlık Alanları")]
        public string UzmanlikAlanlari { get; set; } = string.Empty;

        // Hekimin sisteme giriş yaptığı Identity kullanıcısı.
        // "Veteriner kendi randevularını görür" kuralı bu bağlantı sayesinde uygulanacak.
        // Formdan gelmez, sunucuda atanır; bu yüzden ValidateNever ile doğrulamadan çıkarıldı.
        [ValidateNever]
        public string? KullaniciId { get; set; }

        [ValidateNever]
        public IdentityUser? Kullanici { get; set; }

        // Hekimin verebildiği hizmetler (çoka-çok ilişki).
        [Display(Name = "Verebildiği Hizmetler")]
        public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

        // Hekimin haftalık müsaitlik saatleri (bire-çok ilişki).
        public ICollection<VeterinerMusaitlik> MusaitlikSaatleri { get; set; } = new List<VeterinerMusaitlik>();

        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}
