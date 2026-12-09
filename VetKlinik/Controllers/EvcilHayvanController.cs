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

        public EvcilHayvanController(
            IEvcilHayvanService evcilHayvanService,
            IAsiKaydiService asiKaydiService)
        {
            _evcilHayvanService = evcilHayvanService;
            _asiKaydiService = asiKaydiService;
        }

        private string AktifKullaniciId =>
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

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