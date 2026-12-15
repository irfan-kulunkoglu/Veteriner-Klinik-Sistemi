using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Dtos
{
    // POST /api/giris isteğinin gövdesi: { "email": "...", "sifre": "..." }
    public class GirisDto
    {
        [Required(ErrorMessage = "E-posta zorunludur.")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Şifre zorunludur.")]
        public string? Sifre { get; set; }
    }
}
