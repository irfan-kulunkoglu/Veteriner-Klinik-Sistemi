using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinik.Models
{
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

        [DataType(DataType.DateTime)]
        [Display(Name = "Tarih / Saat")]
        public DateTime BaslangicZamani { get; set; }

        [ValidateNever]
        [Display(Name = "Süre (dakika)")]
        public int SureDakika { get; set; }

        [ValidateNever]
        [Precision(10, 2)]
        [Display(Name = "Ücret (TL)")]
        public decimal Ucret { get; set; }

        [Display(Name = "Durum")]
        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

        [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Muayene Notu")]
        public string? MuayeneNotu { get; set; }

        [ValidateNever]
        [Display(Name = "Oluşturulma Tarihi")]
        public DateTime OlusturulmaTarihi { get; set; } = DateTime.Now;
    }
}
