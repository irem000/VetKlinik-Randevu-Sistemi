using System.ComponentModel.DataAnnotations;

namespace VetKlinik.DTOs
{
    public class AsiListeItemDto
    {
        public int Id { get; set; }
        public int EvcilHayvanId { get; set; }
        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public string Tur { get; set; } = string.Empty;
        public string SahipAdi { get; set; } = string.Empty;
        public string AsiAdi { get; set; } = string.Empty;
        public DateOnly YapildigiTarih { get; set; }
        public DateOnly? SonrakiDozTarihi { get; set; }
        public string? Notlar { get; set; }
        public string DurumMetni { get; set; } = "Planlandı";
    }

    public class AsiFormDto
    {
        [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
        public int EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(120)]
        public string AsiAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
        public DateOnly YapildigiTarih { get; set; }

        [Required(ErrorMessage = "Bir sonraki doz tarihi zorunludur.")]
        public DateOnly SonrakiDozTarihi { get; set; }

        [StringLength(250)]
        public string? Notlar { get; set; }
    }
}
