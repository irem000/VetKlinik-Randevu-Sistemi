using Microsoft.EntityFrameworkCore; // Veritabaný iþlemlerini (DbContext, DbSet) kullanmamýzý saðlar.
using VetKlinik.Models; // Klinik, Hizmet ve Veteriner model sýnýflarýna eriþmemizi saðlar.

namespace VetKlinik.Data
{
    // C# sýnýflarýmýz ile PostgreSQL veritabaný arasýndaki baðlantý katmanýdýr.
    public class VetKlinikDbContext : DbContext
    {
        // Program.cs'den gelen baðlantý ayarlarýný (secrets.json'daki þifre ve veritabaný adý) alýr.
        public VetKlinikDbContext(DbContextOptions<VetKlinikDbContext> options)
            : base(options)
        {
        }

        public DbSet<Klinik> Klinikler { get; set; }       // PostgreSQL'de "Klinikler" tablosunu temsil eder.
        public DbSet<Hizmet> Hizmetler { get; set; }       // PostgreSQL'de "Hizmetler" tablosunu temsil eder.
        public DbSet<Veteriner> Veterinerler { get; set; } // PostgreSQL'de "Veterinerler" tablosunu temsil eder.
    }
}