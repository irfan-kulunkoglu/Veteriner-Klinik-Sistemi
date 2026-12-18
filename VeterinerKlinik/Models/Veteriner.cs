using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinik.Models
{
    public class Veteriner
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad soyad zorunludur.")]
        [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(200, ErrorMessage = "Uzmanlık alanları en fazla 200 karakter olabilir.")]
        [Display(Name = "Uzmanlık Alanları")]
        public string UzmanlikAlanlari { get; set; } = string.Empty;

        [ValidateNever]
        public string? KullaniciId { get; set; }

        [ValidateNever]
        public IdentityUser? Kullanici { get; set; }

        [Display(Name = "Verebildiği Hizmetler")]
        public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

        public ICollection<VeterinerMusaitlik> MusaitlikSaatleri { get; set; } = new List<VeterinerMusaitlik>();

        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}
