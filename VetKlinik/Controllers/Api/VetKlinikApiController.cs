using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using VetKlinik.Data;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Interfaces;

namespace VetKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/vetklinik")]
    public class VetKlinikApiController : ControllerBase
    {
        private readonly VetKlinikDbContext _context;
        private readonly IRandevuService _randevuService;
        private readonly IEvcilHayvanService _evcilHayvanService;

        public VetKlinikApiController(
            VetKlinikDbContext context,
            IRandevuService randevuService,
            IEvcilHayvanService evcilHayvanService)
        {
            _context = context;
            _randevuService = randevuService;
            _evcilHayvanService = evcilHayvanService;
        }

        private string AktifKullaniciId =>
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        private bool PersonelMi =>
            User.IsInRole("Admin") || User.IsInRole("Veteriner");

        // 1. GET /api/vetklinik/veterinerler?uzmanlik=cerrahi&klinikId=1
        [HttpGet("veterinerler")]
        public async Task<ActionResult<List<VeterinerApiDto>>> VeterinerleriGetir(
            [FromQuery] string? uzmanlik,
            [FromQuery] int? klinikId)
        {
            var sorgu = _context.Veterinerler.Include(v => v.Klinik).AsQueryable();

            if (!string.IsNullOrWhiteSpace(uzmanlik))
                sorgu = sorgu.Where(v => v.Uzmanlik.ToLower().Contains(uzmanlik.Trim().ToLower()));

            if (klinikId.HasValue)
                sorgu = sorgu.Where(v => v.KlinikId == klinikId.Value);

            var veterinerler = await sorgu.OrderBy(v => v.AdSoyad).ToListAsync();
            var vetIds = veterinerler.Select(v => v.Id).ToList();

            var musaitlikler = await _context.VeterinerMusaitlikleri
                .Where(m => vetIds.Contains(m.VeterinerId) && m.AktifMi)
                .OrderBy(m => m.Gun)
                .ThenBy(m => m.BaslangicSaati)
                .ToListAsync();

            var sonuc = veterinerler.Select(v => new VeterinerApiDto
            {
                Id = v.Id,
                AdSoyad = v.AdSoyad,
                Uzmanlik = v.Uzmanlik,
                Telefon = v.Telefon,
                KlinikAdi = v.Klinik?.Ad ?? "-",
                MusaitlikSaatleri = musaitlikler
                    .Where(m => m.VeterinerId == v.Id)
                    .Select(m => new MusaitlikApiDto
                    {
                        Gun = m.Gun.ToString(),
                        BaslangicSaati = m.BaslangicSaati.ToString("HH:mm"),
                        BitisSaati = m.BitisSaati.ToString("HH:mm")
                    }).ToList()
            }).ToList();

            return Ok(sonuc);
        }

        // 2. GET /api/vetklinik/uygun-hekimler?hizmetId=1&tarih=2026-12-21
        [HttpGet("uygun-hekimler")]
        public async Task<IActionResult> UygunHekimleriGetir(
            [FromQuery] int hizmetId,
            [FromQuery] DateOnly tarih)
        {
            if (hizmetId <= 0 || tarih == default)
                return BadRequest(new { mesaj = "Geçerli bir hizmetId ve tarih (YYYY-AA-GG) giriniz." });

            if (tarih < DateOnly.FromDateTime(DateTime.Today))
                return BadRequest(new { mesaj = "Geçmiş tarihler için uygun saat sorgulanamaz." });

            if (!await _context.Hizmetler.AnyAsync(h => h.Id == hizmetId))
                return NotFound(new { mesaj = "Belirtilen hizmet bulunamadı." });

            var saatler = await _randevuService.UygunSaatleriGetirAsync(hizmetId, tarih);
            return Ok(saatler);
        }

        // 3. GET /api/vetklinik/hayvanlar/1/asilar
        [HttpGet("hayvanlar/{evcilHayvanId:int}/asilar")]
        [Authorize]
        public async Task<ActionResult<HayvanAsiRaporApiDto>> HayvanAsilariniGetir(int evcilHayvanId)
        {
            var hayvan = await _context.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == evcilHayvanId);
            if (hayvan == null)
                return NotFound(new { mesaj = "Evcil hayvan bulunamadı." });

            if (!PersonelMi && hayvan.SahipId != AktifKullaniciId)
                return Forbid();

            var kayitlar = await _context.AsiKayitlari
                .Where(a => a.EvcilHayvanId == evcilHayvanId)
                .OrderByDescending(a => a.YapildigiTarih)
                .ToListAsync();

            var bugun = DateOnly.FromDateTime(DateTime.Today);
            var dtoList = kayitlar.Select(a =>
            {
                DateOnly? sonraki = a.SonrakiDozTarihi;
                return new AsiGecmisApiDto
                {
                    Id = a.Id,
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih,
                    SonrakiDozTarihi = sonraki,
                    Notlar = a.Notlar
                };
            }).ToList();

            return Ok(new HayvanAsiRaporApiDto
            {
                EvcilHayvanId = hayvan.Id,
                EvcilHayvanAdi = hayvan.Ad,
                GecmisAsilar = dtoList.Where(a => a.YapildigiTarih <= bugun).ToList(),
                YaklasanAsilar = dtoList
                    .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value >= bugun)
                    .OrderBy(a => a.SonrakiDozTarihi)
                    .ToList()
            });
        }

        // 4. GET /api/vetklinik/rapor/hizmet-ozeti?baslangic=2026-12-01&bitis=2026-12-31
        [HttpGet("rapor/hizmet-ozeti")]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<ActionResult<List<HizmetCiroRaporApiDto>>> HizmetCiroRaporu(
            [FromQuery] DateOnly? baslangic,
            [FromQuery] DateOnly? bitis)
        {
            var sorgu = _context.Randevular
                .Include(r => r.Hizmet)
                .Where(r => r.Durum != RandevuDurumu.Reddedildi);

            if (baslangic.HasValue)
            {
                var baslangicUtc = DateTime.SpecifyKind(
                    baslangic.Value.ToDateTime(TimeOnly.MinValue), DateTimeKind.Local).ToUniversalTime();
                sorgu = sorgu.Where(r => r.BaslangicZamani >= baslangicUtc);
            }

            if (bitis.HasValue)
            {
                var bitisUtc = DateTime.SpecifyKind(
                    bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Local).ToUniversalTime();
                sorgu = sorgu.Where(r => r.BaslangicZamani < bitisUtc);
            }

            var veriler = await sorgu
                .Select(r => new
                {
                    HizmetAdi = r.Hizmet != null ? r.Hizmet.Ad : "Bilinmeyen",
                    r.Durum,
                    r.Ucret
                })
                .ToListAsync();

            var rapor = veriler
                .GroupBy(x => x.HizmetAdi)
                .Select(g => new HizmetCiroRaporApiDto
                {
                    HizmetAdi = g.Key,
                    ToplamRandevuSayisi = g.Count(),
                    TamamlananSayisi = g.Count(x => x.Durum == RandevuDurumu.Tamamlandi),
                    TamamlananCiro = g.Where(x => x.Durum == RandevuDurumu.Tamamlandi).Sum(x => x.Ucret),
                    ToplamPlanlananCiro = g.Sum(x => x.Ucret)
                })
                .OrderByDescending(r => r.ToplamRandevuSayisi)
                .ToList();

            return Ok(rapor);
        }

        // 5. POST /api/vetklinik/randevular (201 Created / 400 Bad Request / 403 Forbidden)
        [HttpPost("randevular")]
        [Authorize]
        public async Task<IActionResult> RandevuOlustur([FromBody] RandevuOlusturDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var hayvan = await _evcilHayvanService.DetayGetirAsync(dto.EvcilHayvanId, AktifKullaniciId);
            if (hayvan == null)
                return Forbid();

            var sonuc = await _randevuService.RandevuOlusturAsync(dto, AktifKullaniciId);
            if (!sonuc.Basarili)
                return BadRequest(new { mesaj = sonuc.Mesaj });

            return StatusCode(StatusCodes.Status201Created, new { mesaj = sonuc.Mesaj, randevuId = sonuc.KayitId });
        }
    }
}
