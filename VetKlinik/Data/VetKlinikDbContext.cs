using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data
{
    public class VetKlinikDbContext : IdentityDbContext<AppUser>
    {
        public VetKlinikDbContext(DbContextOptions<VetKlinikDbContext> options)
            : base(options)
        {
        }

        public DbSet<Klinik> Klinikler => Set<Klinik>();
        public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
        public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
        public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
        public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
        public DbSet<Randevu> Randevular => Set<Randevu>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Hizmet>()
                .Property(h => h.Ucret)
                .HasPrecision(10, 2);

            builder.Entity<Randevu>()
                .Property(r => r.Ucret)
                .HasPrecision(10, 2);

            builder.Entity<Randevu>()
                .HasOne(r => r.EvcilHayvan)
                .WithMany(h => h.Randevular)
                .HasForeignKey(r => r.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Randevu>()
                .HasOne(r => r.Veteriner)
                .WithMany()
                .HasForeignKey(r => r.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Randevu>()
                .HasOne(r => r.Hizmet)
                .WithMany()
                .HasForeignKey(r => r.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<VeterinerMusaitlik>()
    .HasOne(m => m.Veteriner)
    .WithMany()
    .HasForeignKey(m => m.VeterinerId)
    .OnDelete(DeleteBehavior.Cascade);

        }
        public DbSet<VeterinerMusaitlik> VeterinerMusaitlikleri { get; set; }

    }
}