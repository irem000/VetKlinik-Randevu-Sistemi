using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data
{
    public static class SeedData
    {
        public static async Task InitializeAsync(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<VetKlinikDbContext>();
            var userManager = serviceProvider.GetRequiredService<UserManager<AppUser>>();
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            string[] roller = ["Admin", "Veteriner", "HayvanSahibi"];
            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                    await roleManager.CreateAsync(new IdentityRole(rol));
            }

            // Ödevde istenen resmi Admin hesabı
            await KullaniciOlusturAsync(userManager, "b241210031@sakarya.edu.tr", "İrem Sunar", "sau", "Admin");

            // Mevcut test hesapları
            await KullaniciOlusturAsync(userManager, "veteriner@vetklinik.com", "Dr. Ahmet Yılmaz", "123456", "Veteriner");
            await KullaniciOlusturAsync(userManager, "zeynep@vetklinik.com", "Dr. Zeynep Kaya", "123456", "Veteriner");
            await KullaniciOlusturAsync(userManager, "mehmet@vetklinik.com", "Dr. Mehmet Demir", "123456", "Veteriner");
            await KullaniciOlusturAsync(userManager, "sahip@vetklinik.com", "İrem Sunar", "123456", "HayvanSahibi");

            var klinik = await context.Klinikler.FirstOrDefaultAsync();
            if (klinik == null)
            {
                klinik = new Klinik
                {
                    Ad = "VetKlinik Merkez Şube",
                    Adres = "Serdivan / Sakarya",
                    Telefon = "0264 000 00 00",
                    AcilisSaati = new TimeOnly(9, 0),
                    KapanisSaati = new TimeOnly(18, 0)
                };
                context.Klinikler.Add(klinik);
                await context.SaveChangesAsync();
            }

            var ahmet = await VeterinerGarantileAsync(context, klinik.Id, "Dr. Ahmet Yılmaz", "Küçük Hayvan ve Dahiliye", "0555 000 00 01");
            var zeynep = await VeterinerGarantileAsync(context, klinik.Id, "Dr. Zeynep Kaya", "Cerrahi ve Diş Sağlığı", "0555 000 00 02");
            var mehmet = await VeterinerGarantileAsync(context, klinik.Id, "Dr. Mehmet Demir", "Egzotik Hayvan ve Dermatoloji", "0555 000 00 03");

            // Hekim müsaitlik saatleri (farklı gün/saat aralıkları)
            await MusaitlikGarantileAsync(context, ahmet.Id,
                [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday],
                new TimeOnly(9, 0), new TimeOnly(17, 0));

            await MusaitlikGarantileAsync(context, zeynep.Id,
                [DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday],
                new TimeOnly(10, 0), new TimeOnly(18, 0));

            await MusaitlikGarantileAsync(context, mehmet.Id,
                [DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday],
                new TimeOnly(9, 0), new TimeOnly(18, 0));

            if (!await context.Hizmetler.AnyAsync())
            {
                context.Hizmetler.AddRange(
                    new Hizmet { Ad = "Genel Muayene", Aciklama = "Kapsamlı fiziksel muayene ve sağlık kontrolü", Ucret = 500m, SureDakika = 30 },
                    new Hizmet { Ad = "Karma Aşı Uygulaması", Aciklama = "Yıllık koruyucu karma aşı ve aşı karnesi kaydı", Ucret = 350m, SureDakika = 20 },
                    new Hizmet { Ad = "İç-Dış Parazit Uygulaması", Aciklama = "Koruyucu iç ve dış parazit tedavisi", Ucret = 300m, SureDakika = 20 }
                );
                await context.SaveChangesAsync();
            }
        }

        private static async Task<Veteriner> VeterinerGarantileAsync(
            VetKlinikDbContext context, int klinikId, string adSoyad, string uzmanlik, string telefon)
        {
            var mevcut = await context.Veterinerler.FirstOrDefaultAsync(v => v.AdSoyad == adSoyad);
            if (mevcut != null) return mevcut;

            var vet = new Veteriner
            {
                AdSoyad = adSoyad,
                Uzmanlik = uzmanlik,
                Telefon = telefon,
                KlinikId = klinikId
            };
            context.Veterinerler.Add(vet);
            await context.SaveChangesAsync();
            return vet;
        }

        private static async Task MusaitlikGarantileAsync(
            VetKlinikDbContext context, int veterinerId, DayOfWeek[] gunler, TimeOnly baslangic, TimeOnly bitis)
        {
            if (await context.VeterinerMusaitlikleri.AnyAsync(m => m.VeterinerId == veterinerId))
                return;

            foreach (var gun in gunler)
            {
                context.VeterinerMusaitlikleri.Add(new VeterinerMusaitlik
                {
                    VeterinerId = veterinerId,
                    Gun = gun,
                    BaslangicSaati = baslangic,
                    BitisSaati = bitis,
                    AktifMi = true
                });
            }
            await context.SaveChangesAsync();
        }

        private static async Task KullaniciOlusturAsync(
            UserManager<AppUser> userManager, string email, string fullName, string password, string role)
        {
            var mevcut = await userManager.FindByEmailAsync(email);
            if (mevcut != null)
            {
                if (!await userManager.IsInRoleAsync(mevcut, role))
                    await userManager.AddToRoleAsync(mevcut, role);
                return;
            }

            var user = new AppUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, password);
            if (result.Succeeded)
                await userManager.AddToRoleAsync(user, role);
            }
        }
    }
}