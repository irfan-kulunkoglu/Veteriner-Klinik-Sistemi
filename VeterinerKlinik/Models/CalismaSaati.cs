using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    // Kliniğin haftalık çalışma saatleri. Haftanın her günü için bir kayıt tutulur.
    // Tek klinik olduğu için ayrı bir Klinik tablosuna gerek yok.
    // IValidatableObject: iki alanı birlikte kontrol eden kurallar (kapanış > açılış) için.
    public class CalismaSaati : IValidatableObject
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Gün seçin.")]
        [Display(Name = "Gün")]
        public DayOfWeek Gun { get; set; }

        // TimeOnly: yalnızca saat bilgisi (ör. 09:00). Tarih kısmı gereksiz olduğu için DateTime yerine bu kullanıldı.
        [DataType(DataType.Time)]
        [Required(ErrorMessage = "Açılış saati zorunludur.")]
        [Display(Name = "Açılış Saati")]
        public TimeOnly AcilisSaati { get; set; }

        [DataType(DataType.Time)]
        [Required(ErrorMessage = "Kapanış saati zorunludur.")]
        [Display(Name = "Kapanış Saati")]
        public TimeOnly KapanisSaati { get; set; }

        // Sunucu tarafında ModelState.IsValid kontrol edilirken otomatik çağrılır.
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
