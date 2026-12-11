using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinik.Models
{
    // Veteriner ekleme/düzenleme formunun modeli (ViewModel).
    // Neden doğrudan Veteriner entity'si kullanılmadı?
    //  - Formda entity'de olmayan alanlar var: hekimin giriş hesabı için e-posta ve parola.
    //  - Hizmetler checkbox ile seçiliyor; formdan Hizmet nesneleri değil, seçili Id'ler gelir.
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

        // İşaretlenen checkbox'ların value değerleri (hizmet Id'leri) bu listeye dolar.
        [Display(Name = "Verebildiği Hizmetler")]
        public List<int> SeciliHizmetIdleri { get; set; } = [];

        // --- Yalnızca yeni hekim eklenirken: hekimin sisteme giriş hesabı ---
        // Düzenleme sayfasında bu alanlar gösterilmez; controller'da doğrulamadan çıkarılır.
        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
        [Display(Name = "Giriş E-postası")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Parola zorunludur.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Parola en az {2} karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Parola")]
        public string? Sifre { get; set; }

        // Formda checkbox listesini çizmek için tüm hizmetler. Formdan gelmez.
        [ValidateNever]
        public List<Hizmet> TumHizmetler { get; set; } = [];
    }
}
