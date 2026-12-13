using VeterinerKlinik.Models;

namespace VeterinerKlinik.Helpers
{
    // Randevu durumunun sayfalarda Türkçe adı ve Bootstrap rozet (badge) rengi.
    public static class RandevuDurumlari
    {
        public static string Ad(RandevuDurumu durum) => durum switch
        {
            RandevuDurumu.Bekliyor => "Bekliyor",
            RandevuDurumu.Onaylandi => "Onaylandı",
            RandevuDurumu.Reddedildi => "Reddedildi",
            RandevuDurumu.Tamamlandi => "Tamamlandı",
            _ => durum.ToString()
        };

        public static string RozetSinifi(RandevuDurumu durum) => durum switch
        {
            RandevuDurumu.Bekliyor => "bg-warning text-dark",
            RandevuDurumu.Onaylandi => "bg-success",
            RandevuDurumu.Reddedildi => "bg-danger",
            RandevuDurumu.Tamamlandi => "bg-secondary",
            _ => "bg-light text-dark"
        };
    }
}
