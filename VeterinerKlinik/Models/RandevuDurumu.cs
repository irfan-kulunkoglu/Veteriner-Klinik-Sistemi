using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    // Randevunun yaşam döngüsü. Veritabanında sayı olarak saklanır (Bekliyor = 0, ...).
    // Display adları sayfalarda Türkçe karakterli göstermek için.
    public enum RandevuDurumu
    {
        [Display(Name = "Bekliyor")]
        Bekliyor = 0,

        [Display(Name = "Onaylandı")]
        Onaylandi = 1,

        [Display(Name = "Reddedildi")]
        Reddedildi = 2,

        [Display(Name = "Tamamlandı")]
        Tamamlandi = 3
    }
}
