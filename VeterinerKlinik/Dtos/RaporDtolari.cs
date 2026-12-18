namespace VeterinerKlinik.Dtos
{
    public record HizmetRaporuDto(
        DateOnly? Baslangic,
        DateOnly? Bitis,
        int ToplamRandevu,
        decimal ToplamCiro,
        List<HizmetRaporSatiriDto> Hizmetler);

    public record HizmetRaporSatiriDto(
        int HizmetId,
        string HizmetAdi,
        int RandevuSayisi,
        int BekleyenSayisi,
        int OnaylananSayisi,
        int TamamlananSayisi,
        int ReddedilenSayisi,
        decimal Ciro);
}
