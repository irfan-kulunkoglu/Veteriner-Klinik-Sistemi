namespace VeterinerKlinik.Dtos
{
    // Hizmet türüne göre randevu sayısı ve ciro raporu.
    public record HizmetRaporuDto(
        DateOnly? Baslangic,
        DateOnly? Bitis,
        int ToplamRandevu,
        decimal ToplamCiro,
        List<HizmetRaporSatiriDto> Hizmetler);

    // Ciro: onaylanmış ve tamamlanmış randevuların ücret toplamı
    // (bekleyen, reddedilen randevular ciroya katılmaz).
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
