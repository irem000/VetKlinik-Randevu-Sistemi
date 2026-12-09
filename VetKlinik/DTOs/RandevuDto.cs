using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;

namespace VetKlinik.DTOs
{
    public class RandevuOlusturDto
    {
        [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
        public int EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
        public int VeterinerId { get; set; }

        [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
        public int HizmetId { get; set; }

        [Required(ErrorMessage = "Randevu tarih ve saati zorunludur.")]
        public DateTime BaslangicZamani { get; set; }
    }

    public class RandevuListeDto
    {
        public int Id { get; set; }
        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public string SahipAdi { get; set; } = string.Empty;
        public string VeterinerAdi { get; set; } = string.Empty;
        public string HizmetAdi { get; set; } = string.Empty;
        public DateTime BaslangicZamani { get; set; }
        public DateTime BitisZamani { get; set; }
        public decimal Ucret { get; set; }
        public RandevuDurumu Durum { get; set; }
        public string? MuayeneNotu { get; set; }
    }

    public class UygunSaatDto
    {
        public int VeterinerId { get; set; }
        public string VeterinerAdi { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public List<string> MusaitSaatler { get; set; } = new();
    }

    public class IslemSonucuDto
    {
        public bool Basarili { get; set; }
        public string Mesaj { get; set; } = string.Empty;
        public int? KayitId { get; set; }

        public static IslemSonucuDto Tamam(string mesaj, int? kayitId = null) =>
            new() { Basarili = true, Mesaj = mesaj, KayitId = kayitId };

        public static IslemSonucuDto Hata(string mesaj) =>
            new() { Basarili = false, Mesaj = mesaj };
    }
}