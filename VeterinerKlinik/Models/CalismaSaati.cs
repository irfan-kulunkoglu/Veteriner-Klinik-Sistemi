using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    public class CalismaSaati : IValidatableObject
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Gün seçin.")]
        [Display(Name = "Gün")]
        public DayOfWeek Gun { get; set; }

        [DataType(DataType.Time)]
        [Required(ErrorMessage = "Açılış saati zorunludur.")]
        [Display(Name = "Açılış Saati")]
        public TimeOnly AcilisSaati { get; set; }

        [DataType(DataType.Time)]
        [Required(ErrorMessage = "Kapanış saati zorunludur.")]
        [Display(Name = "Kapanış Saati")]
        public TimeOnly KapanisSaati { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (KapanisSaati <= AcilisSaati)
            {
                yield return new ValidationResult(
                    "Kapanış saati açılış saatinden sonra olmalıdır.",
                    [nameof(KapanisSaati)]);
            }
        }
    }
}
