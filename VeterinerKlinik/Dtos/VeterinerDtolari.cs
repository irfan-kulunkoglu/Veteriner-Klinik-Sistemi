using VeterinerKlinik.Helpers;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Dtos
{
    public record HizmetOzetDto(int Id, string Ad, int SureDakika, decimal Ucret);

    public record MusaitlikDto(string Gun, string Baslangic, string Bitis);

    public record VeterinerDto(
        int Id,
        string AdSoyad,
        string UzmanlikAlanlari,
        List<HizmetOzetDto> Hizmetler,
        List<MusaitlikDto> MusaitlikSaatleri)
    {
        public static VeterinerDto Donustur(Veteriner v) => new(
            v.Id,
            v.AdSoyad,
            v.UzmanlikAlanlari,
            v.Hizmetler
                .OrderBy(h => h.Ad)
                .Select(h => new HizmetOzetDto(h.Id, h.Ad, h.SureDakika, h.Ucret))
                .ToList(),
            v.MusaitlikSaatleri
                .OrderBy(m => Gunler.SiraNo(m.Gun)).ThenBy(m => m.BaslangicSaati)
                .Select(m => new MusaitlikDto(Gunler.Ad(m.Gun), m.BaslangicSaati.ToString("HH:mm"), m.BitisSaati.ToString("HH:mm")))
                .ToList());
    }
}
