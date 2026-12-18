using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class VeterinerMusaitlik
    {
        public int Id { get; set; }

        [Required]
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        [Required]
        public DayOfWeek Gun { get; set; }

        [Required]
        public TimeOnly BaslangicSaati { get; set; }

        [Required]
        public TimeOnly BitisSaati { get; set; }

        public bool AktifMi { get; set; } = true;
    }
}
