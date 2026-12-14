using VeterinerKlinik.Helpers;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Dtos
{
    // DTO (Data Transfer Object): API'nin dışarıya döndürdüğü veri biçimi.
    // Entity'yi doğrudan döndürmüyoruz çünkü:
    //  - Entity'de dışarı verilmemesi gereken alanlar var (ör. Veteriner.KullaniciId, hesap bilgileri).
    //  - Entity'ler birbirine bağlı (Veteriner -> Hizmet -> Veteriner ...); JSON'a çevirirken döngüye girer.
    //  - Veritabanı yapısı değişse bile API'nin cevabı aynı kalabilir.
    // "record": yalnızca veri taşıyan, değişmez (immutable) küçük sınıflar için kısa yazım.

    public record HizmetOzetDto(int Id, string Ad, int SureDakika, decimal Ucret);

    public record MusaitlikDto(string Gun, string Baslangic, string Bitis);

    public record VeterinerDto(
        int Id,
        string AdSoyad,
        string UzmanlikAlanlari,
        List<HizmetOzetDto> Hizmetler,
        List<MusaitlikDto> MusaitlikSaatleri)
    {
        // Entity -> DTO dönüşümü tek yerde.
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
