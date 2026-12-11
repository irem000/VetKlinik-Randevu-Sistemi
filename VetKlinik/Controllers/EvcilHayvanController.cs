using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VetKlinik.DTOs;
using VetKlinik.Services.Interfaces;

namespace VetKlinik.Controllers
{
    [Authorize]
    public class EvcilHayvanController : Controller
    {
        private readonly IEvcilHayvanService _evcilHayvanService;
        private readonly IAsiKaydiService _asiKaydiService;
        private readonly IWebHostEnvironment _env;

        private static readonly string[] IzinliUzantilar = [".jpg", ".jpeg", ".png", ".webp", ".gif"];
        private const long MaksimumDosyaBoyutu = 5 * 1024 * 1024; // 5 MB

        public EvcilHayvanController(
            IEvcilHayvanService evcilHayvanService,
            IAsiKaydiService asiKaydiService,
            IWebHostEnvironment env)
        {
            _evcilHayvanService = evcilHayvanService;
            _asiKaydiService = asiKaydiService;
            _env = env;
        }

        private string AktifKullaniciId =>
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        private async Task<(bool Basarili, string? Url, string? Hata)> FotografYukleAsync(IFormFile? dosya)
        {
            if (dosya == null || dosya.Length == 0)
                return (true, null, null);

            if (dosya.Length > MaksimumDosyaBoyutu)
                return (false, null, "Fotoğraf boyutu en fazla 5 MB olabilir.");

            var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
            if (!IzinliUzantilar.Contains(uzanti))
                return (false, null, "Yalnızca JPG, PNG, WEBP veya GIF formatında görsel yükleyebilirsiniz.");

            var klasorYolu = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar");
            Directory.CreateDirectory(klasorYolu);

            var dosyaAdi = $"{Guid.NewGuid():N}{uzanti}";
            var tamYol = Path.Combine(klasorYolu, dosyaAdi);

            await using var stream = new FileStream(tamYol, FileMode.Create);
            await dosya.CopyToAsync(stream);

            return (true, $"/uploads/hayvanlar/{dosyaAdi}", null);
        }

        // Kullanıcının kendi evcil hayvanlarını listeler
        public async Task<IActionResult> Index()
        {
            var hayvanlar = await _evcilHayvanService.KullanicininHayvanlariniGetirAsync(AktifKullaniciId);
            return View(hayvanlar);
        }

        // Evcil hayvan detayı ve aşı takvimi (IDOR korumalı)
        public async Task<IActionResult> Detay(int id)
        {
            bool adminMi = User.IsInRole("Admin") || User.IsInRole("Veteriner");
            var hayvan = await _evcilHayvanService.DetayGetirAsync(id, AktifKullaniciId, adminMi);

            if (hayvan == null)
                return NotFound("Evcil hayvan bulunamadı veya bu kaydı görüntüleme yetkiniz yok.");

            var asilar = await _asiKaydiService.HayvanAsiTakvimiGetirAsync(id, AktifKullaniciId, adminMi);
            ViewBag.AsiTakvimi = asilar;

            return View(hayvan);
        }

        [HttpGet]
        public IActionResult Ekle()
        {
            return View(new EvcilHayvanOlusturDto
            {
                DogumTarihi = DateOnly.FromDateTime(DateTime.Today.AddYears(-1))
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(EvcilHayvanOlusturDto dto)
        {
            if (!ModelState.IsValid)
                return View(dto);

            var yukleme = await FotografYukleAsync(dto.FotografDosyasi);
            if (!yukleme.Basarili)
            {
                ModelState.AddModelError(nameof(dto.FotografDosyasi), yukleme.Hata!);
                return View(dto);
            }

            if (yukleme.Url != null)
            {
                dto.FotografUrl = yukleme.Url;
            }

            var sonuc = await _evcilHayvanService.EkleAsync(dto, AktifKullaniciId);
            if (!sonuc.Basarili)
            {
                ModelState.AddModelError(string.Empty, sonuc.Mesaj);
                return View(dto);
            }

            TempData["Basari"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var hayvan = await _evcilHayvanService.DetayGetirAsync(id, AktifKullaniciId);
            if (hayvan == null)
                return NotFound("Düzenlemek istediğiniz evcil hayvan bulunamadı veya size ait değil.");

            var dto = new EvcilHayvanOlusturDto
            {
                Ad = hayvan.Ad,
                Tur = hayvan.Tur,
                Irk = hayvan.Irk,
                DogumTarihi = hayvan.DogumTarihi,
                Kilo = hayvan.Kilo,
                FotografUrl = hayvan.FotografUrl
            };

            ViewBag.HayvanId = id;
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, EvcilHayvanOlusturDto dto)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.HayvanId = id;
                return View(dto);
            }

            var yukleme = await FotografYukleAsync(dto.FotografDosyasi);
            if (!yukleme.Basarili)
            {
                ModelState.AddModelError(nameof(dto.FotografDosyasi), yukleme.Hata!);
                ViewBag.HayvanId = id;
                return View(dto);
            }

            if (yukleme.Url != null)
            {
                dto.FotografUrl = yukleme.Url;
            }

            var sonuc = await _evcilHayvanService.GuncelleAsync(id, dto, AktifKullaniciId);
            if (!sonuc.Basarili)
            {
                ModelState.AddModelError(string.Empty, sonuc.Mesaj);
                ViewBag.HayvanId = id;
                return View(dto);
            }

            TempData["Basari"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var sonuc = await _evcilHayvanService.SilAsync(id, AktifKullaniciId);
            TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }
    }
}