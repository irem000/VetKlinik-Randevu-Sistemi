using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Interfaces;

namespace VetKlinik.Services
{
    public class AsiKaydiService : IAsiKaydiService 
    { 
        private readonly VetKlinikDbContext _context;

        public AsiKaydiService(VetKlinikDbContext context)
        {
            _context = context;
        }

        public async Task<List<AsiTakvimiDto>> HayvanAsiTakvimiGetirAsync(int hayvanId, string istekYapanUserId, bool yetkiliMi = false)
        {
            var hayvanQuery = _context.EvcilHayvanlar.Where(h => h.Id == hayvanId);
            if (!yetkiliMi)
            {
                hayvanQuery = hayvanQuery.Where(h => h.SahipId == istekYapanUserId);
            }

            var hayvan = await hayvanQuery.FirstOrDefaultAsync();
            if (hayvan == null)
            {
                return new List<AsiTakvimiDto>();
            }

            var bugun = DateOnly.FromDateTime(DateTime.Today);

            return await _context.AsiKayitlari
                .Where(a => a.EvcilHayvanId == hayvan.Id)
                .OrderByDescending(a => a.YapildigiTarih)
                .Select(a => new AsiTakvimiDto
                { 
                    Id = a.Id,
                    EvcilHayvanAdi = hayvan.Ad,
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih,
                    SonrakiDozTarihi = a.SonrakiDozTarihi,
                    YaklasiyorMu = a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value <= bugun.AddDays(30),
                    Notlar = a.Notlar
                })
                .ToListAsync();
        }

        public async Task<List<AsiTakvimiDto>> HayvanAdiIleAsiTakvimiGetirAsync(string hayvanAdi, string sahipId)
        {
            if (string.IsNullOrWhiteSpace(hayvanAdi))
            {
                return new List<AsiTakvimiDto>();
            }

            var arananAd = hayvanAdi.Trim().ToLower();
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.SahipId == sahipId && h.Ad.ToLower() == arananAd);

            if (hayvan == null)
            {
                return new List<AsiTakvimiDto>();
            }

            return await HayvanAsiTakvimiGetirAsync(hayvan.Id, sahipId, yetkiliMi: false);
        }

        public async Task<IslemSonucuDto> AsiKaydiEkleAsync(AsiKaydiOlusturDto dto, string veterinerUserId)
        {
            bool hayvanVarMi = await _context.EvcilHayvanlar.AnyAsync(h => h.Id == dto.EvcilHayvanId);
            if (!hayvanVarMi)
            {
                return IslemSonucuDto.Hata("Belirtilen evcil hayvan bulunamadı.");
            }

            if (dto.SonrakiDozTarihi.HasValue && dto.SonrakiDozTarihi.Value < dto.YapildigiTarih)
            {
                return IslemSonucuDto.Hata("Sonraki doz tarihi, aşının yapıldığı tarihten önce olamaz.");
            }

            var kayit = new AsiKaydi
            {
                EvcilHayvanId = dto.EvcilHayvanId,
                AsiAdi = dto.AsiAdi.Trim(), 
                YapildigiTarih = dto.YapildigiTarih,
                SonrakiDozTarihi = dto.SonrakiDozTarihi,
                Notlar = string.IsNullOrWhiteSpace(dto.Notlar) ? null : dto.Notlar.Trim()
            };

            _context.AsiKayitlari.Add(kayit);
            await _context.SaveChangesAsync();

            return IslemSonucuDto.Tamam("Aşı kaydı başarıyla eklendi.", kayit.Id);
        }
    }
}
