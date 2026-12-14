using System.ComponentModel.DataAnnotations;
using VeterinerKlinik.Helpers;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Dtos
{
    // API'nin döndürdüğü randevu. İlişkili kayıtların yalnızca adları verilir.
    public record RandevuDto(
        int Id,
        string EvcilHayvan,
        string Hizmet,
        string Veteriner,
        DateTime Baslangic,
        DateTime Bitis,
        int SureDakika,
        decimal Ucret,
        string Durum,
        string? MuayeneNotu)
    {
        // Not: randevu EvcilHayvan, Hizmet ve Veteriner Include edilerek yüklenmiş olmalı.
        public static RandevuDto Donustur(Randevu r) => new(
            r.Id,
            r.EvcilHayvan?.Ad ?? "",
            r.Hizmet?.Ad ?? "",
            r.Veteriner?.AdSoyad ?? "",
            r.BaslangicZamani,
            r.BaslangicZamani.AddMinutes(r.SureDakika),
            r.SureDakika,
            r.Ucret,
            RandevuDurumlari.Ad(r.Durum),
            r.MuayeneNotu);
    }

    // POST /api/randevular isteğinin gövdesi (JSON). [ApiController] bu kurallar
    // sağlanmazsa action'a hiç girmeden otomatik 400 Bad Request döner.
    public class RandevuOlusturDto
    {
        [Required(ErrorMessage = "EvcilHayvanId zorunludur.")]
        public int? EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "HizmetId zorunludur.")]
        public int? HizmetId { get; set; }

        [Required(ErrorMessage = "VeterinerId zorunludur.")]
        public int? VeterinerId { get; set; }

        [Required(ErrorMessage = "BaslangicZamani zorunludur.")]
        public DateTime? BaslangicZamani { get; set; }
    }

    // GET /api/randevular/uygun-saatler cevabı:
    // seçilen gün ve hizmet için boş saati olan hekimler ve boş başlangıç saatleri.
    public record UygunSaatlerDto(
        int HizmetId,
        string HizmetAdi,
        int SureDakika,
        DateOnly Tarih,
        string Gun,
        List<UygunHekimDto> Hekimler);

    public record UygunHekimDto(int VeterinerId, string AdSoyad, List<string> BosSaatler);

    // Hata cevaplarında kullanılan basit gövde: { "hata": "..." }
    public record HataDto(string Hata);
}
