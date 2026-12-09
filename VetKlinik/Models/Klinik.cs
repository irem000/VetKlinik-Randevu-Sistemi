namespace VetKlinik.Models
{
    public class Klinik
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Adres { get; set; } = string.Empty;
        public string Telefon { get; set; } = string.Empty;
        public TimeOnly AcilisSaati { get; set; }
        public TimeOnly KapanisSaati { get; set; }
    }
}