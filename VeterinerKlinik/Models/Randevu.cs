using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinik.Models
{
    // Bir evcil hayvan için, belirli bir hekimden, belirli bir hizmet için alınan randevu.
    public class Randevu
    {
        public int Id { get; set; }

        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        [Display(Name = "Hizmet")]
        public int HizmetId { get; set; }
        public Hizmet? Hizmet { get; set; }

        [Display(Name = "Veteriner")]
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        // Randevunun başlangıcı. Bitiş = BaslangicZamani + SureDakika (çakışma kontrolünde kullanılacak).
        [DataType(DataType.DateTime)]
        [Display(Name = "Tarih / Saat")]
        public DateTime BaslangicZamani { get; set; }

        // Süre ve ücret, randevu oluşturulurken hizmetten KOPYALANIR.
        // Böylece hizmetin fiyatı veya süresi sonradan değişirse eski randevular etkilenmez.
        // Kullanıcı girmez, sunucu atar.
        [ValidateNever]
        [Display(Name = "Süre (dakika)")]
        public int SureDakika { get; set; }

        [ValidateNever]
        [Precision(10, 2)]
        [Display(Name = "Ücret (TL)")]
        public decimal Ucret { get; set; }

        // Her randevu "Bekliyor" olarak başlar; Admin veya ilgili hekim onaylar/reddeder.
        [Display(Name = "Durum")]
        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

        // Randevu tamamlandıktan sonra hekimin girdiği not.
        [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Muayene Notu")]
        public string? MuayeneNotu { get; set; }

        [ValidateNever]
        [Display(Name = "Oluşturulma Tarihi")]
        public DateTime OlusturulmaTarihi { get; set; } = DateTime.Now;
    }
}
