using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinik.Models
{
    // Bir evcil hayvana yapılmış aşı.
    public class AsiKaydi : IValidatableObject
    {
        public int Id { get; set; }

        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }

        [ValidateNever]
        public EvcilHayvan? EvcilHayvan { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
        [Display(Name = "Aşı Adı")]
        public string AsiAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Yapıldığı Tarih")]
        public DateOnly YapildigiTarih { get; set; }

        // Tek dozluk aşılarda sonraki doz olmayabilir, bu yüzden nullable (DateOnly?).
        // "Yaklaşan aşılar" sorgusu bu alana göre yapılacak.
        [DataType(DataType.Date)]
        [Display(Name = "Sonraki Doz Tarihi")]
        public DateOnly? SonrakiDozTarihi { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (YapildigiTarih > DateOnly.FromDateTime(DateTime.Today))
            {
                yield return new ValidationResult("Yapıldığı tarih ileri bir tarih olamaz.", [nameof(YapildigiTarih)]);
            }
            if (SonrakiDozTarihi.HasValue && SonrakiDozTarihi <= YapildigiTarih)
            {
                yield return new ValidationResult("Sonraki doz, aşının yapıldığı tarihten sonra olmalıdır.", [nameof(SonrakiDozTarihi)]);
            }
        }
    }
}
