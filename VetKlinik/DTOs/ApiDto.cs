namespace VetKlinik.DTOs
{
    public class MusaitlikApiDto
    {
        public string Gun { get; set; } = string.Empty;
        public string BaslangicSaati { get; set; } = string.Empty;
        public string BitisSaati { get; set; } = string.Empty;
    }

    public class VeterinerApiDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string Uzmanlik { get; set; } = string.Empty;
        public string Telefon { get; set; } = string.Empty;
        public string KlinikAdi { get; set; } = string.Empty;
        public List<MusaitlikApiDto> MusaitlikSaatleri { get; set; } = new();
    }

    public class AsiGecmisApiDto
    {
        public int Id { get; set; }
        public string AsiAdi { get; set; } = string.Empty;
        public DateOnly YapildigiTarih { get; set; }
        public DateOnly? SonrakiDozTarihi { get; set; }
        public string? Notlar { get; set; }
    }

    public class HayvanAsiRaporApiDto
    {
        public int EvcilHayvanId { get; set; }
        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public List<AsiGecmisApiDto> GecmisAsilar { get; set; } = new();
        public List<AsiGecmisApiDto> YaklasanAsilar { get; set; } = new();
    }

    public class HizmetCiroRaporApiDto
    {
        public string HizmetAdi { get; set; } = string.Empty;
        public int ToplamRandevuSayisi { get; set; }
        public int TamamlananSayisi { get; set; }
        public decimal TamamlananCiro { get; set; }
        public decimal ToplamPlanlananCiro { get; set; }
    }
}
