using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using VetKlinik.Data;
using VetKlinik.DTOs;
using VetKlinik.Models;

namespace VetKlinik.Controllers
{
    [Authorize]
    public class AsiController : Controller
    {
        private readonly VetKlinikDbContext _context;

        public AsiController(VetKlinikDbContext context)
        {
            _context = context;
        }

        private string AktifKullaniciId =>
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        private bool PersonelMi =>
            User.IsInRole("Veteriner") || User.IsInRole("Admin");

        private async Task HayvanListesiniYukleAsync()
        {
            var sorgu = _context.EvcilHayvanlar.AsQueryable();
            if (!PersonelMi)
                sorgu = sorgu.Where(h => h.SahipId == AktifKullaniciId);

            ViewBag.Hayvanlar = await sorgu.OrderBy(h => h.Ad).ToListAsync();
        }

        // GET: /Asi
        public async Task<IActionResult> Index(int? evcilHayvanId, string? filtre)
        {
            var sorgu = from a in _context.AsiKayitlari
                        join h in _context.EvcilHayvanlar on a.EvcilHayvanId equals h.Id
                        join u in _context.Users on h.SahipId equals u.Id
                        select new { Asi = a, Hayvan = h, Sahip = u };

            if (!PersonelMi)
                sorgu = sorgu.Where(x => x.Hayvan.SahipId == AktifKullaniciId);

            if (evcilHayvanId.HasValue)
                sorgu = sorgu.Where(x => x.Asi.EvcilHayvanId == evcilHayvanId.Value);

            var hamListe = await sorgu
                .OrderByDescending(x => x.Asi.YapildigiTarih)
                .ToListAsync();

            var bugun = DateOnly.FromDateTime(DateTime.Today);
            var liste = hamListe.Select(x =>
            {
                DateOnly? sonraki = x.Asi.SonrakiDozTarihi;
                string durum = !sonraki.HasValue
                    ? "Tek Doz"
                    : sonraki.Value < bugun
                        ? "Gecikti"
                        : sonraki.Value <= bugun.AddDays(30)
                            ? "Yaklaşıyor"
                            : "Güncel";

                return new AsiListeItemDto
                {
                    Id = x.Asi.Id,
                    EvcilHayvanId = x.Hayvan.Id,
                    EvcilHayvanAdi = x.Hayvan.Ad,
                    Tur = x.Hayvan.Tur,
                    SahipAdi = x.Sahip.FullName,
                    AsiAdi = x.Asi.AsiAdi,
                    YapildigiTarih = x.Asi.YapildigiTarih,
                    SonrakiDozTarihi = sonraki,
                    Notlar = x.Asi.Notlar,
                    DurumMetni = durum
                };
            }).ToList();

            if (filtre == "yaklasan")
                liste = liste.Where(x => x.DurumMetni is "Yaklaşıyor" or "Gecikti").ToList();

            await HayvanListesiniYukleAsync();
            ViewBag.PersonelMi = PersonelMi;
            ViewBag.SeciliHayvanId = evcilHayvanId;
            ViewBag.SeciliFiltre = filtre;
            return View(liste);
        }

        // GET: /Asi/Create
        [Authorize(Roles = "Veteriner,Admin")]
        public async Task<IActionResult> Create(int? evcilHayvanId)
        {
            await HayvanListesiniYukleAsync();
            var bugun = DateOnly.FromDateTime(DateTime.Today);
            return View(new AsiFormDto
            {
                EvcilHayvanId = evcilHayvanId ?? 0,
                YapildigiTarih = bugun,
                SonrakiDozTarihi = bugun.AddYears(1)
            });
        }

        // POST: /Asi/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Veteriner,Admin")]
        public async Task<IActionResult> Create(AsiFormDto dto)
        {
            if (dto.SonrakiDozTarihi < dto.YapildigiTarih)
                ModelState.AddModelError(nameof(dto.SonrakiDozTarihi), "Sonraki doz tarihi yapıldığı tarihten önce olamaz.");

            if (!await _context.EvcilHayvanlar.AnyAsync(h => h.Id == dto.EvcilHayvanId))
                ModelState.AddModelError(nameof(dto.EvcilHayvanId), "Geçerli bir evcil hayvan seçiniz.");

            if (!ModelState.IsValid)
            {
                await HayvanListesiniYukleAsync();
                return View(dto);
            }

            _context.AsiKayitlari.Add(new AsiKaydi
            {
                EvcilHayvanId = dto.EvcilHayvanId,
                AsiAdi = dto.AsiAdi.Trim(),
                YapildigiTarih = dto.YapildigiTarih,
                SonrakiDozTarihi = dto.SonrakiDozTarihi,
                Notlar = dto.Notlar?.Trim()
            });
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Aşı kaydı oluşturuldu.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Asi/Edit/5
        [Authorize(Roles = "Veteriner,Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var kayit = await _context.AsiKayitlari.FindAsync(id);
            if (kayit == null) return NotFound();

            DateOnly? sonraki = kayit.SonrakiDozTarihi;
            await HayvanListesiniYukleAsync();
            ViewBag.AsiId = id;

            return View(new AsiFormDto
            {
                EvcilHayvanId = kayit.EvcilHayvanId,
                AsiAdi = kayit.AsiAdi,
                YapildigiTarih = kayit.YapildigiTarih,
                SonrakiDozTarihi = sonraki ?? kayit.YapildigiTarih.AddYears(1),
                Notlar = kayit.Notlar
            });
        }

        // POST: /Asi/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Veteriner,Admin")]
        public async Task<IActionResult> Edit(int id, AsiFormDto dto)
        {
            if (dto.SonrakiDozTarihi < dto.YapildigiTarih)
                ModelState.AddModelError(nameof(dto.SonrakiDozTarihi), "Sonraki doz tarihi yapıldığı tarihten önce olamaz.");

            if (!ModelState.IsValid)
            {
                await HayvanListesiniYukleAsync();
                ViewBag.AsiId = id;
                return View(dto);
            }

            var kayit = await _context.AsiKayitlari.FindAsync(id);
            if (kayit == null) return NotFound();

            kayit.EvcilHayvanId = dto.EvcilHayvanId;
            kayit.AsiAdi = dto.AsiAdi.Trim();
            kayit.YapildigiTarih = dto.YapildigiTarih;
            kayit.SonrakiDozTarihi = dto.SonrakiDozTarihi;
            kayit.Notlar = dto.Notlar?.Trim();

            await _context.SaveChangesAsync();
            TempData["Basari"] = "Aşı kaydı güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Asi/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Veteriner,Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var kayit = await _context.AsiKayitlari.FindAsync(id);
            if (kayit == null)
            {
                TempData["Hata"] = "Aşı kaydı bulunamadı.";
                return RedirectToAction(nameof(Index));
            }

            _context.AsiKayitlari.Remove(kayit);
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Aşı kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
