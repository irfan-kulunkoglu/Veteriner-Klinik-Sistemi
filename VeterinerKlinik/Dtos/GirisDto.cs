using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Dtos
{
    public class GirisDto
    {
        [Required(ErrorMessage = "E-posta zorunludur.")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Şifre zorunludur.")]
        public string? Sifre { get; set; }
    }
}
