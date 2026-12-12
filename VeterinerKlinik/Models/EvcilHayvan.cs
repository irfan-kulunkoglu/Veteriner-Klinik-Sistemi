using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinik.Models
{
    // Bir üyeye (hayvan sahibine) ait evcil hayvan. Bir üyenin birden fazla hayvanı olabilir.
    public class EvcilHayvan : IValidatableObject
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
        [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
        [Display(Name = "Adı")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür zorunludur.")]
        [StringLength(50, ErrorMessage = "Tür en fazla 50 karakter olabilir.")]
        [Display(Name = "Tür")]
        public string Tur { get; set; } = string.Empty;   // Kedi, Köpek, Kuş...

        [StringLength(50, ErrorMessage = "Irk en fazla 50 karakter olabilir.")]
        [Display(Name = "Irk")]
        public string? Irk { get; set; }                   // Bilinmeyebilir, bu yüzden isteğe bağlı

        // DateOnly: yalnızca tarih (saat yok).
        [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Doğum Tarihi")]
        public DateOnly DogumTarihi { get; set; }

        [Required(ErrorMessage = "Kilo zorunludur.")]
        [Range(0.01, 500, ErrorMessage = "Kilo 0,01 ile 500 kg arasında olmalıdır.")]
        [Precision(6, 2)]
        [Display(Name = "Kilo (kg)")]
        public decimal Kilo { get; set; }

        // Fotoğrafın kendisi değil, wwwroot altındaki dosya yolu saklanır. İsteğe bağlı.
        // Formdan değil, yüklenen dosyadan sunucuda atanır.
        [ValidateNever]
        [StringLength(255)]
        [Display(Name = "Fotoğraf")]
        public string? FotografYolu { get; set; }

        // Sahibin Identity kullanıcı Id'si. Sahiplik kontrolü bu alan üzerinden yapılacak.
        // Formdan alınmaz; giriş yapmış kullanıcıdan sunucuda atanır (aksi halde kullanıcı
        // formu değiştirip hayvanı başkasının üzerine kaydedebilirdi).
        [ValidateNever]
        public string SahipId { get; set; } = string.Empty;

        [ValidateNever]
        public IdentityUser? Sahip { get; set; }

        public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();

        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            {
                yield return new ValidationResult("Doğum tarihi ileri bir tarih olamaz.", [nameof(DogumTarihi)]);
            }
        }
    }
}
