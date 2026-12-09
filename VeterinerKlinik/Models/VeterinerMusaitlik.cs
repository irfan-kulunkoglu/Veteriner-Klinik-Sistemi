using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    // Bir hekimin haftanın belirli bir gününde çalıştığı saat aralığı.
    // Örnek: Ali Hekim, Pazartesi 09:00 - 13:00.
    // Randevu yalnızca bu aralıkların içine alınabilecek.
    public class VeterinerMusaitlik
    {
        public int Id { get; set; }

        [Display(Name = "Veteriner")]
        public int VeterinerId { get; set; }

        public Veteriner? Veteriner { get; set; }

        [Display(Name = "Gün")]
        public DayOfWeek Gun { get; set; }

        [DataType(DataType.Time)]
        [Display(Name = "Başlangıç Saati")]
        public TimeOnly BaslangicSaati { get; set; }

        [DataType(DataType.Time)]
        [Display(Name = "Bitiş Saati")]
        public TimeOnly BitisSaati { get; set; }
    }
}
