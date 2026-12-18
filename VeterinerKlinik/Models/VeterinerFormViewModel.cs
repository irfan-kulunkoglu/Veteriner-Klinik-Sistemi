using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinik.Models
{
    public class VeterinerFormViewModel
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

        [Display(Name = "Verebildiği Hizmetler")]
        public List<int> SeciliHizmetIdleri { get; set; } = [];

        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
        [Display(Name = "Giriş E-postası")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Parola zorunludur.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Parola en az {2} karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Parola")]
        public string? Sifre { get; set; }

        [ValidateNever]
        public List<Hizmet> TumHizmetler { get; set; } = [];
    }
}
