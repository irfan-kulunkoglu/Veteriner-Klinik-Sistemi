using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    // Kliniğin haftalık çalışma saatleri. Haftanın her günü için bir kayıt tutulur.
    // Tek klinik olduğu için ayrı bir Klinik tablosuna gerek yok.
    public class CalismaSaati
    {
        public int Id { get; set; }

        [Display(Name = "Gün")]
        public DayOfWeek Gun { get; set; }

        // TimeOnly: yalnızca saat bilgisi (ör. 09:00). Tarih kısmı gereksiz olduğu için DateTime yerine bu kullanıldı.
        [DataType(DataType.Time)]
        [Display(Name = "Açılış Saati")]
        public TimeOnly AcilisSaati { get; set; }

        [DataType(DataType.Time)]
        [Display(Name = "Kapanış Saati")]
        public TimeOnly KapanisSaati { get; set; }
    }
}
