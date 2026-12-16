using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinik.Models
{
    // Klinikte verilen bir hizmet: muayene, aşı, kısırlaştırma, diş temizliği vb.
    public class Hizmet
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [StringLength(100, ErrorMessage = "Hizmet adı en fazla 100 karakter olabilir.")]
        [Display(Name = "Hizmet Adı")]
        public string Ad { get; set; } = string.Empty;

        // Randevu çakışma hesabında bu süre kullanılacak.
        [Required(ErrorMessage = "Süre zorunludur.")]
        [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
        [Display(Name = "Süre (dakika)")]
        public int SureDakika { get; set; }

        // Para değerleri için decimal kullanılır; Precision veritabanında decimal(10,2) sütunu oluşturur.
        [Required(ErrorMessage = "Ücret zorunludur.")]
        [Range(0, 100000, ErrorMessage = "Ücret 0 ile 100.000 arasında olmalıdır.")]
        [Precision(10, 2)]
        [Display(Name = "Ücret (TL)")]
        public decimal Ucret { get; set; }

        // Bu hizmeti verebilen veterinerler (çoka-çok ilişki).
        public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
    }
}
