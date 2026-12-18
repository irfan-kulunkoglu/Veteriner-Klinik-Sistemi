namespace VeterinerKlinik.Dtos
{
    public record AsiTakvimiDto(
        int EvcilHayvanId,
        string HayvanAdi,
        List<AsiDto> Gecmis,
        List<YaklasanAsiDto> Yaklasan);

    public record AsiDto(int Id, string AsiAdi, DateOnly YapildigiTarih, DateOnly? SonrakiDozTarihi);

    public record YaklasanAsiDto(string AsiAdi, DateOnly SonrakiDozTarihi, int KalanGun, string Durum);

    public record EvcilHayvanDto(int Id, string Ad, string Tur, string? Irk, DateOnly DogumTarihi, decimal Kilo);
}
