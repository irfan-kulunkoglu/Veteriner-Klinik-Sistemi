namespace VeterinerKlinik.Dtos
{
    // Bir evcil hayvanın aşı geçmişi ve yaklaşan dozları.
    public record AsiTakvimiDto(
        int EvcilHayvanId,
        string HayvanAdi,
        List<AsiDto> Gecmis,
        List<YaklasanAsiDto> Yaklasan);

    public record AsiDto(int Id, string AsiAdi, DateOnly YapildigiTarih, DateOnly? SonrakiDozTarihi);

    // KalanGun: bugünden sonraki doza kaç gün kaldığı (eksi ise o kadar gün gecikmiş).
    // Durum: "Gecikti", "Yaklaşıyor" (30 gün içinde) veya "Planlandı".
    public record YaklasanAsiDto(string AsiAdi, DateOnly SonrakiDozTarihi, int KalanGun, string Durum);

    // Evcil hayvan listesi için kısa bilgi.
    public record EvcilHayvanDto(int Id, string Ad, string Tur, string? Irk, DateOnly DogumTarihi, decimal Kilo);
}
