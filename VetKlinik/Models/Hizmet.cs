namespace VetKlinik.Models
{
    public class Hizmet
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Aciklama { get; set; } = string.Empty;
        public decimal Ucret { get; set; }
        public int SureDakika { get; set; }
    }
}