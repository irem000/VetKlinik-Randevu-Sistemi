using Microsoft.AspNetCore.Mvc;
// MVC Controller, ActionResult ve View iþlemlerini kullanmak için eklenir.
using Microsoft.EntityFrameworkCore;
// Asenkron veritabaný metodlarýný (ToListAsync, FindAsync, SaveChangesAsync) saðlar.
using VetKlinik.Data;
// VetKlinikDbContext sýnýfýna eriþim saðlar.
using VetKlinik.Models;
// Klinik model sýnýfýna eriþim saðlar.

namespace VetKlinik.Controllers
{
    // /Klinik adresine gelen istekleri yöneten denetleyici sýnýfýdýr.
    public class KlinikController : Controller
    {
        private readonly VetKlinikDbContext _context;
        // Veritabaný iþlemlerini gerçekleþtirmek için DbContext referansýný tutar.

        public KlinikController(VetKlinikDbContext context)
        {
            _context = context;
            // Dependency Injection ile gelen VetKlinikDbContext nesnesini sýnýfa atar.
        }

        // GET: /Klinik -> Tüm klinikleri listeleyip Index view'ýna gönderir.
        public async Task<IActionResult> Index()
        {
            var klinikler = await _context.Klinikler.ToListAsync();
            // Klinikler tablosundaki tüm kayýtlarý veritabanýndan asenkron olarak çeker.
            return View(klinikler);
            // Çekilen klinik listesini Views/Klinik/Index.cshtml sayfasýna iletir.
        }

        // GET: /Klinik/Create -> Yeni klinik ekleme formunu açar.
        public IActionResult Create()
        {
            return View();
            // Boþ bir klinik ekleme formu (Views/Klinik/Create.cshtml) döndürür.
        }

        // POST: /Klinik/Create -> Formdan gönderilen yeni kliniði veritabanýna kaydeder.
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Sahte istek (CSRF) saldýrýlarýna karþý formu korur.
        public async Task<IActionResult> Create(Klinik klinik)
        {
            if (ModelState.IsValid)
            {
                // Modeldeki doðrulama kurallarý (örneðin zorunlu alanlar) saðlanmýþsa çalýþýr.
                _context.Add(klinik);
                // Yeni Klinik kaydýný DbContext takip listesine ekler.
                await _context.SaveChangesAsync();
                // Deðiþiklikleri PostgreSQL'deki Klinikler tablosuna kalýcý olarak yazar.
                return RedirectToAction(nameof(Index));
                // Kayýt tamamlanýnca klinik listesi sayfasýna geri yönlendirir.
            }
            return View(klinik);
            // Doðrulama hatasý varsa girilen verilerle birlikte formu tekrar gösterir.
        }

        // GET: /Klinik/Edit/5 -> Düzenlenecek kliniðin mevcut bilgilerini forma getirir.
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            // URL'de id parametresi verilmemiþse 404 NotFound döndürür.

            var klinik = await _context.Klinikler.FindAsync(id);
            // Verilen Id deðerine sahip klinik kaydýný veritabanýnda arar.
            if (klinik == null) return NotFound();
            // Kayýt bulunamazsa 404 NotFound döndürür.

            return View(klinik);
            // Bulunan klinik verisini düzenleme ekranýna (Views/Klinik/Edit.cshtml) gönderir.
        }

        // POST: /Klinik/Edit/5 -> Düzenlenen klinik bilgilerini veritabanýnda günceller.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Klinik klinik)
        {
            if (id != klinik.Id) return NotFound();
            // Rota id'si ile formdaki klinik Id'si uyuþmuyorsa 404 döndürür.

            if (ModelState.IsValid)
            {
                _context.Update(klinik);
                // Güncellenen klinik nesnesini Modified (deðiþtirilmiþ) olarak iþaretler.
                await _context.SaveChangesAsync();
                // Güncellemeyi PostgreSQL veritabanýna kaydeder.
                return RedirectToAction(nameof(Index));
                // Güncelleme sonrasý liste ekranýna döner.
            }
            return View(klinik);
            // Hata varsa formu tekrar gösterir.
        }

        // POST: /Klinik/Delete/5 -> Seçilen kliniði veritabanýndan siler.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var klinik = await _context.Klinikler.FindAsync(id);
            // Silinecek kliniði Id'ye göre veritabanýndan bulur.
            if (klinik != null)
            {
                _context.Klinikler.Remove(klinik);
                // Kliniði silinmek üzere iþaretler.
                await _context.SaveChangesAsync();
                // Silme iþlemini PostgreSQL'de uygular.
            }
            return RedirectToAction(nameof(Index));
            // Silme sonrasýnda klinik listesine geri döner.
        }
    }
}