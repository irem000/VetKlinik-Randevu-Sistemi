using System.ComponentModel.DataAnnotations;

namespace VetKlinik.DTOs
{
    public class AsiKaydiOlusturDto
    {
        [Required]
        public int EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100)]
        public string AsiAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
        public DateOnly YapildigiTarih { get; set; }

        public DateOnly? SonrakiDozTarihi { get; set; }

        [StringLength(250)]
        public string? Notlar { get; set; }
    }

    public class AsiTakvimiDto
    {
        public int Id { get; set; }
        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public string AsiAdi { get; set; } = string.Empty;
        public DateOnly YapildigiTarih { get; set; }
        public DateOnly? SonrakiDozTarihi { get; set; }
        public bool YaklasiyorMu { get; set; }
        public string? Notlar { get; set; }
    }
}