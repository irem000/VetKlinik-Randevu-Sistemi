using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class EvcilHayvan
    {
        public int Id { get; set; }

        [Required]
        public string SahipId { get; set; } = string.Empty;
        public AppUser? Sahip { get; set; }

        [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
        [StringLength(60)]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür bilgisi zorunludur.")]
        [StringLength(50)]
        public string Tur { get; set; } = string.Empty; // Kedi, Köpek, Kuş vb.

        [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
        [StringLength(60)]
        public string Irk { get; set; } = string.Empty;

        [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
        public DateOnly DogumTarihi { get; set; }

        [Range(0.05, 200, ErrorMessage = "Kilo 0.05 ile 200 kg arasında olmalıdır.")]
        public double Kilo { get; set; }

        public string? FotografUrl { get; set; }

        public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}