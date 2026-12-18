using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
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
