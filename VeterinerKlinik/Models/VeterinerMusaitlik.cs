using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    // Bir hekimin haftanın belirli bir gününde çalıştığı saat aralığı.
    // Örnek: Ali Hekim, Pazartesi 09:00 - 13:00.
    // Randevu yalnızca bu aralıkların içine alınabilecek.
    public class VeterinerMusaitlik : IValidatableObject
    {
        public int Id { get; set; }

        [Display(Name = "Veteriner")]
        public int VeterinerId { get; set; }

        public Veteriner? Veteriner { get; set; }

        [Required(ErrorMessage = "Gün seçin.")]
        [Display(Name = "Gün")]
        public DayOfWeek Gun { get; set; }

        [DataType(DataType.Time)]
        [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
        [Display(Name = "Başlangıç Saati")]
        public TimeOnly BaslangicSaati { get; set; }

        [DataType(DataType.Time)]
        [Required(ErrorMessage = "Bitiş saati zorunludur.")]
        [Display(Name = "Bitiş Saati")]
        public TimeOnly BitisSaati { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (BitisSaati <= BaslangicSaati)
            {
                yield return new ValidationResult(
                    "Bitiş saati başlangıç saatinden sonra olmalıdır.",
                    [nameof(BitisSaati)]);
            }
        }
    }
}
