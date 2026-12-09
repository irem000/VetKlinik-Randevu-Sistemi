namespace VetKlinik.Models
{
    public class Veteriner
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string Uzmanlik { get; set; } = string.Empty;
        public string Telefon { get; set; } = string.Empty;
        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }
    }
}