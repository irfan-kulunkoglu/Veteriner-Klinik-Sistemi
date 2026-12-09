using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    // Bir evcil hayvana yapılmış aşı.
    public class AsiKaydi
    {
        public int Id { get; set; }

        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }

        public EvcilHayvan? EvcilHayvan { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
        [Display(Name = "Aşı Adı")]
        public string AsiAdi { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        [Display(Name = "Yapıldığı Tarih")]
        public DateOnly YapildigiTarih { get; set; }

        // Tek dozluk aşılarda sonraki doz olmayabilir, bu yüzden nullable (DateOnly?).
        // "Yaklaşan aşılar" sorgusu bu alana göre yapılacak.
        [DataType(DataType.Date)]
        [Display(Name = "Sonraki Doz Tarihi")]
        public DateOnly? SonrakiDozTarihi { get; set; }
    }
}
