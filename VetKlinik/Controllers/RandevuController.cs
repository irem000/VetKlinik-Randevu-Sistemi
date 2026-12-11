using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using VetKlinik.Data;
using VetKlinik.DTOs;
using VetKlinik.Services.Interfaces;

namespace VetKlinik.Controllers
{
    [Authorize]
    public class RandevuController : Controller
    {
        private readonly IRandevuService _randevuService;
        private readonly IEvcilHayvanService _evcilHayvanService;
        private readonly IAsiKaydiService _asiKaydiService;
        private readonly VetKlinikDbContext _context;

        public RandevuController(
            IRandevuService randevuService,
            IEvcilHayvanService evcilHayvanService,
            IAsiKaydiService asiKaydiService,
            VetKlinikDbContext context)
        {
            _randevuService = randevuService;
            _evcilHayvanService = evcilHayvanService;
            _asiKaydiService = asiKaydiService;
            _context = context;
        }

        private string AktifKullaniciId =>
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        private async Task FormVerileriniYukleAsync()
        {
            ViewBag.Hayvanlar = await _evcilHayvanService.KullanicininHayvanlariniGetirAsync(AktifKullaniciId);
            ViewBag.Hizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
            ViewBag.Veterinerler = await _context.Veterinerler.OrderBy(v => v.AdSoyad).ToListAsync();
        }

        // Hayvan sahibi kendi randevularını, veteriner hekim ise kendisine atanan randevuları görür
        public async Task<IActionResult> Index()
        {
            bool veterinerMi = User.IsInRole("Veteriner");
            ViewBag.VeterinerMi = veterinerMi;

            var randevular = veterinerMi
                ? await _randevuService.VeterinerRandevulariniGetirAsync(AktifKullaniciId)
                : await _randevuService.KullaniciRandevulariniGetirAsync(AktifKullaniciId);

            return View(randevular);
        }

        // Seçilen hizmet ve tarih için uygun veteriner saatlerini JSON döner (AJAX için)
        [HttpGet]
        public async Task<IActionResult> UygunSaatler(int hizmetId, DateOnly tarih)
        {
            var saatler = await _randevuService.UygunSaatleriGetirAsync(hizmetId, tarih);
            return Json(saatler);
        }

        [HttpGet]
        public async Task<IActionResult> Olustur()
        {
            if (User.IsInRole("Veteriner"))
            {
                TempData["Hata"] = "Veteriner hekim hesapları randevu oluşturamaz; hasta randevularını bu panelden yönetebilirsiniz.";
                return RedirectToAction(nameof(Index));
            }

            await FormVerileriniYukleAsync();

            return View(new RandevuOlusturDto
            {
                BaslangicZamani = DateTime.Today.AddDays(1).AddHours(10)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Olustur(RandevuOlusturDto dto)
        {
            if (User.IsInRole("Veteriner"))
            {
                TempData["Hata"] = "Veteriner hekim hesapları randevu oluşturamaz.";
                return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid)
            {
                await FormVerileriniYukleAsync();
                return View(dto);
            }

            // IDOR koruması: Kullanıcı yalnızca kendi evcil hayvanı için randevu alabilir
            var hayvan = await _evcilHayvanService.DetayGetirAsync(dto.EvcilHayvanId, AktifKullaniciId);
            if (hayvan == null)
            {
                ModelState.AddModelError(string.Empty, "Seçilen evcil hayvan bulunamadı veya size ait değil.");
                await FormVerileriniYukleAsync();
                return View(dto);
            }

            var sonuc = await _randevuService.RandevuOlusturAsync(dto, AktifKullaniciId);
            if (!sonuc.Basarili)
            {
                ModelState.AddModelError(string.Empty, sonuc.Mesaj);
                await FormVerileriniYukleAsync();
                return View(dto);
            }

            TempData["Basari"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        // Hayvan sahibi işi çıktığında kendi randevusunu iptal edip silebilir
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var sonuc = await _randevuService.RandevuSilAsync(id, AktifKullaniciId);
            TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        // Veteriner veya Admin randevuyu onaylar / reddeder
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Veteriner,Admin")]
        public async Task<IActionResult> DurumGuncelle(int id, bool onayla)
        {
            bool adminMi = User.IsInRole("Admin");
            var sonuc = await _randevuService.DurumGuncelleAsync(id, onayla, AktifKullaniciId, adminMi);

            TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        // Veteriner hekim muayeneyi tamamlar ve not ekler
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Veteriner")]
        public async Task<IActionResult> MuayeneTamamla(int id, string muayeneNotu)
        {
            var sonuc = await _randevuService.MuayeneTamamlaAsync(id, muayeneNotu, AktifKullaniciId);

            TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        // Veteriner hekim muayene sırasında hastaya yeni aşı kaydı işler
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Veteriner")]
        public async Task<IActionResult> AsiKaydiEkle(AsiKaydiOlusturDto dto)
        {
            if (!ModelState.IsValid)
            {
                TempData["Hata"] = "Aşı kaydı bilgileri eksik veya hatalı.";
                return RedirectToAction(nameof(Index));
            }

            var sonuc = await _asiKaydiService.AsiKaydiEkleAsync(dto, AktifKullaniciId);
            TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }
    }
}