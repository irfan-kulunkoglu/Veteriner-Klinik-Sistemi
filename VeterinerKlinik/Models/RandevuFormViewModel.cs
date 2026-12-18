using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    public class RandevuFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Evcil hayvan seçin.")]
        [Display(Name = "Evcil Hayvan")]
        public int? EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "Hizmet seçin.")]
        [Display(Name = "Hizmet")]
        public int? HizmetId { get; set; }

        [Required(ErrorMessage = "Veteriner seçin.")]
        [Display(Name = "Veteriner")]
        public int? VeterinerId { get; set; }

        [Required(ErrorMessage = "Tarih ve saat seçin.")]
        [DataType(DataType.DateTime)]
        [Display(Name = "Tarih / Saat")]
        public DateTime? BaslangicZamani { get; set; }
    }
}
