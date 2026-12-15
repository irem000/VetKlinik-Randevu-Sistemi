using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers
{
    public class HizmetController : Controller
    {
        private readonly VetKlinikDbContext _context;

        public HizmetController(VetKlinikDbContext context)
        {
            _context = context;
        }

        private bool IsClinicStaff()
        {
            return User?.Identity?.IsAuthenticated == true &&
                   (User.IsInRole("Veteriner") || User.IsInRole("Admin"));
        }

        private async Task EnsureDefaultServicesAsync()
        {
            var mevcutAdlar = await _context.Hizmetler
                .Select(h => h.Ad)
                .ToListAsync();

            var mevcutSet = new HashSet<string>(mevcutAdlar, StringComparer.OrdinalIgnoreCase);

            var varsayilanHizmetler = new List<Hizmet>
            {
                new() { Ad = "Genel Klinik Muayene", Aciklama = "Detaylı fiziksel muayene, ateş, nabız ve genel sağlık değerlendirmesi.", Ucret = 950m, SureDakika = 30 },
                new() { Ad = "Acil Müdahale ve Stabilizasyon", Aciklama = "Travma, zehirlenme veya ani rahatsızlıklarda acil ilk müdahale ve destek.", Ucret = 2200m, SureDakika = 45 },
                new() { Ad = "Karma Aşı Uygulaması", Aciklama = "Temel viral hastalıklara karşı koruyucu aşı uygulaması ve muayene.", Ucret = 1150m, SureDakika = 20 },
                new() { Ad = "Kuduz Aşısı", Aciklama = "Yasal ve koruyucu kuduz aşısı uygulaması ve kayıt işlemi.", Ucret = 900m, SureDakika = 15 },
                new() { Ad = "Lösemi (FeLV) Aşısı", Aciklama = "Kediler için feline lösemi virüsüne karşı koruyucu aşı.", Ucret = 1250m, SureDakika = 20 },
                new() { Ad = "İç ve Dış Parazit Uygulaması", Aciklama = "Kene, pire ve bağırsak parazitlerine karşı koruyucu uygulama.", Ucret = 850m, SureDakika = 15 },
                new() { Ad = "Mikroçip Uygulaması ve Kayıt", Aciklama = "ISO standartlarında mikroçip takılması ve veri tabanı kaydı.", Ucret = 1400m, SureDakika = 20 },
                new() { Ad = "Kedi Kısırlaştırma (Ovariohisterektomi / Orşiektomi)", Aciklama = "Anestezi altında steril cerrahi kısırlaştırma ve taburcu kontrolü.", Ucret = 5500m, SureDakika = 75 },
                new() { Ad = "Köpek Kısırlaştırma", Aciklama = "Anestezi altında cerrahi kısırlaştırma operasyonu ve ağrı yönetimi.", Ucret = 7500m, SureDakika = 90 },
                new() { Ad = "Diş Taşı Temizliği ve Polisaj", Aciklama = "Ultrasonik cihazla tartar temizliği, diş eti kontrolü ve polisaj.", Ucret = 3800m, SureDakika = 60 },
                new() { Ad = "Dijital Röntgen Çekimi", Aciklama = "Kemik, eklem, göğüs veya karın bölgesi için radyografik görüntüleme.", Ucret = 1300m, SureDakika = 20 },
                new() { Ad = "Ultrasonografi", Aciklama = "İç organların ve gebelik durumunun ultrason ile detaylı incelenmesi.", Ucret = 1600m, SureDakika = 30 },
                new() { Ad = "Tam Kan Sayımı (Hemogram)", Aciklama = "Kırmızı/beyaz kan hücreleri ve trombosit değerlerinin laboratuvar analizi.", Ucret = 1100m, SureDakika = 25 },
                new() { Ad = "Biyokimya Kan Paneli", Aciklama = "Karaciğer, böbrek ve metabolik fonksiyonların kan testi ile değerlendirilmesi.", Ucret = 1850m, SureDakika = 30 },
                new() { Ad = "İdrar ve Dışkı Tahlili", Aciklama = "Parazit yumurtası, enfeksiyon ve metabolik bulguların mikroskobik analizi.", Ucret = 800m, SureDakika = 25 },
                new() { Ad = "Yara Bakımı ve Pansuman", Aciklama = "Açık yara temizliği, dikiş/pansuman değişimi ve enfeksiyon kontrolü.", Ucret = 950m, SureDakika = 25 },
                new() { Ad = "Serum / Sıvı Tedavisi", Aciklama = "Dehidrasyon veya tedavi desteği için damar içi/deri altı sıvı uygulaması.", Ucret = 1200m, SureDakika = 45 },
                new() { Ad = "Kulak Temizliği ve Tedavisi", Aciklama = "Kulak kanalı muayenesi, temizliği ve otit/akar bakımı.", Ucret = 750m, SureDakika = 20 },
                new() { Ad = "Tırnak Kesimi ve Pati Bakımı", Aciklama = "Tırnak kısaltma, törpüleme ve pati tabanı koruyucu bakım.", Ucret = 500m, SureDakika = 15 },
                new() { Ad = "Medikal Tüy Bakımı (Tıraş / Tarama)", Aciklama = "Keçeleşmiş tüylerin açılması veya hijyen amaçlı tıraş uygulaması.", Ucret = 1350m, SureDakika = 45 },
                new() { Ad = "Yurt Dışı Seyahat Sağlık Karnesi ve Kontrol", Aciklama = "Pasaport kontrolü, klinik muayene ve çıkış sağlık belgesi düzenleme.", Ucret = 1750m, SureDakika = 30 },
                new() { Ad = "Beslenme ve Kilo Kontrol Danışmanlığı", Aciklama = "Yaş, tür ve sağlık durumuna göre günlük mama ve porsiyon planı.", Ucret = 700m, SureDakika = 25 }
            };

            var eklenecekler = varsayilanHizmetler
                .Where(h => !mevcutSet.Contains(h.Ad))
                .ToList();

            if (eklenecekler.Count > 0)
            {
                _context.Hizmetler.AddRange(eklenecekler);
                await _context.SaveChangesAsync();
            }
        }

        // GET: Hizmet
        public async Task<IActionResult> Index()
        {
            await EnsureDefaultServicesAsync();

            var hizmetler = await _context.Hizmetler
                .OrderBy(h => h.Ad)
                .ToListAsync();

            ViewBag.IsClinicStaff = IsClinicStaff();
            return View(hizmetler);
        }

        // GET: Hizmet/Create
        public IActionResult Create()
        {
            if (!IsClinicStaff())
                return RedirectToAction(nameof(Index));

            return View();
        }

        // POST: Hizmet/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Hizmet hizmet)
        {
            if (!IsClinicStaff())
                return RedirectToAction(nameof(Index));

            if (ModelState.IsValid)
            {
                _context.Add(hizmet);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(hizmet);
        }

        // GET: Hizmet/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (!IsClinicStaff())
                return RedirectToAction(nameof(Index));

            if (id == null) return NotFound();

            var hizmet = await _context.Hizmetler.FindAsync(id);
            if (hizmet == null) return NotFound();

            return View(hizmet);
        }

        // POST: Hizmet/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Hizmet hizmet)
        {
            if (!IsClinicStaff())
                return RedirectToAction(nameof(Index));

            if (id != hizmet.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(hizmet);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await _context.Hizmetler.AnyAsync(e => e.Id == hizmet.Id))
                        return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(hizmet);
        }

        // GET: Hizmet/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (!IsClinicStaff())
                return RedirectToAction(nameof(Index));

            if (id == null) return NotFound();

            var hizmet = await _context.Hizmetler
                .FirstOrDefaultAsync(m => m.Id == id);
            if (hizmet == null) return NotFound();

            return View(hizmet);
        }

        // POST: Hizmet/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!IsClinicStaff())
                return RedirectToAction(nameof(Index));

            var hizmet = await _context.Hizmetler.FindAsync(id);
            if (hizmet != null)
            {
                _context.Hizmetler.Remove(hizmet);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}