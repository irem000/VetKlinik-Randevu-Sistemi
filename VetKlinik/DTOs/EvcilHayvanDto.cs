using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace VetKlinik.DTOs
{
    public class EvcilHayvanOlusturDto
    {
        [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
        [StringLength(60)]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür bilgisi zorunludur.")]
        [StringLength(50)]
        public string Tur { get; set; } = string.Empty;

        [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
        [StringLength(60)]
        public string Irk { get; set; } = string.Empty;

        [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
        public DateOnly DogumTarihi { get; set; }

        [Range(0.05, 200, ErrorMessage = "Kilo 0.05 ile 200 kg arasında olmalıdır.")]
        public double Kilo { get; set; }

        public string? FotografUrl { get; set; }

        public IFormFile? FotografDosyasi { get; set; }
    }

    public class EvcilHayvanListeDto
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Tur { get; set; } = string.Empty;
        public string Irk { get; set; } = string.Empty;
        public DateOnly DogumTarihi { get; set; }
        public double Kilo { get; set; }
        public string? FotografUrl { get; set; }
        public int ToplamAsiSayisi { get; set; }
    }
}