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
                {
                    await roleManager.CreateAsync(new IdentityRole(rol));
                }
            }

            await KullaniciOlusturAsync(userManager, "admin@vetklinik.com", "Sistem Yöneticisi", "123456", "Admin");
            await KullaniciOlusturAsync(userManager, "b241210063@sakarya.edu.tr", "Admin Öğrenci", "sau", "Admin");
            await KullaniciOlusturAsync(userManager, "veteriner@vetklinik.com", "Dr. Ahmet Yılmaz", "123456", "Veteriner");
            await KullaniciOlusturAsync(userManager, "zeynep@vetklinik.com", "Dr. Zeynep Kaya", "123456", "Veteriner");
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

            if (!await context.Veterinerler.AnyAsync(v => v.AdSoyad == "Dr. Ahmet Yılmaz"))
            {
                context.Veterinerler.Add(new Veteriner
                {
                    AdSoyad = "Dr. Ahmet Yılmaz",
                    Uzmanlik = "Dahiliye ve Aşı",
                    Telefon = "0555 000 00 01",
                    KlinikId = klinik.Id
                });
            }

            if (!await context.Veterinerler.AnyAsync(v => v.AdSoyad == "Dr. Zeynep Kaya"))
            {
                context.Veterinerler.Add(new Veteriner
                {
                    AdSoyad = "Dr. Zeynep Kaya",
                    Uzmanlik = "Cerrahi ve Diş Sağlığı",
                    Telefon = "0555 000 00 02",
                    KlinikId = klinik.Id
                });
            }

            if (!await context.Hizmetler.AnyAsync())
            {
                context.Hizmetler.AddRange(
                    new Hizmet
                    {
                        Ad = "Genel Muayene",
                        Aciklama = "Kapsamlı fiziksel muayene ve sağlık kontrolü",
                        Ucret = 500m,
                        SureDakika = 30
                    },
                    new Hizmet
                    {
                        Ad = "Karma Aşı Uygulaması",
                        Aciklama = "Yıllık koruyucu karma aşı ve aşı karnesi kaydı",
                        Ucret = 350m,
                        SureDakika = 20
                    },
                    new Hizmet
                    {
                        Ad = "İç-Dış Parazit Uygulaması",
                        Aciklama = "Koruyucu iç ve dış parazit tedavisi",
                        Ucret = 300m,
                        SureDakika = 20
                    }
                );
            }

            await context.SaveChangesAsync();
        }

        private static async Task KullaniciOlusturAsync(
            UserManager<AppUser> userManager,
            string email,
            string fullName,
            string password,
            string role)
        {
            var mevcut = await userManager.FindByEmailAsync(email);
            if (mevcut != null) return;

            var user = new AppUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, password);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(user, role);
            }
        }
    }
}
