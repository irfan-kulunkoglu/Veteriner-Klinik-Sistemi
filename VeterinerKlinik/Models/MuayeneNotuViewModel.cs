using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinik.Models
{
    // Hekimin muayene notu formu. Formdan yalnızca Id ve not gelir;
    // Randevu, sayfanın üstünde bilgi göstermek için sunucuda doldurulur.
    public class MuayeneNotuViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Muayene notu zorunludur.")]
        [StringLength(2000, MinimumLength = 10, ErrorMessage = "Muayene notu {2} ile {1} karakter arasında olmalıdır.")]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Muayene Notu")]
        public string? MuayeneNotu { get; set; }

        [ValidateNever]
        public Randevu? Randevu { get; set; }
    }
}
