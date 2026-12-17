using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Interfaces;
 
namespace VetKlinik.Services
{
    public class EvcilHayvanService : IEvcilHayvanService
    {
        private readonly VetKlinikDbContext _context;

        public EvcilHayvanService(VetKlinikDbContext context)
        {
            _context = context;
        }

        public async Task<List<EvcilHayvanListeDto>> KullanicininHayvanlariniGetirAsync(string sahipId)
        {
            return await _context.EvcilHayvanlar
                .Where(h => h.SahipId == sahipId)
                .OrderBy(h => h.Ad) 
                .Select(h => new EvcilHayvanListeDto
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    Tur = h.Tur, 
                    Irk = h.Irk,
                    DogumTarihi = h.DogumTarihi,
                    Kilo = h.Kilo,
                    FotografUrl = h.FotografUrl,
                    ToplamAsiSayisi = _context.AsiKayitlari.Count(a => a.EvcilHayvanId == h.Id)
                })
                .ToListAsync();
        }

        public async Task<EvcilHayvanListeDto?> DetayGetirAsync(int hayvanId, string istekYapanUserId, bool adminMi = false)
        {
            var query = _context.EvcilHayvanlar.Where(h => h.Id == hayvanId);

            if (!adminMi)
            {
                query = query.Where(h => h.SahipId == istekYapanUserId);
            }

            return await query
                .Select(h => new EvcilHayvanListeDto
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    Tur = h.Tur,
                    Irk = h.Irk,
                    DogumTarihi = h.DogumTarihi,
                    Kilo = h.Kilo,
                    FotografUrl = h.FotografUrl,
                    ToplamAsiSayisi = _context.AsiKayitlari.Count(a => a.EvcilHayvanId == h.Id)
                })
                .FirstOrDefaultAsync();
        }

        public async Task<IslemSonucuDto> EkleAsync(EvcilHayvanOlusturDto dto, string sahipId)
        {
            var hayvan = new EvcilHayvan
            {
                SahipId = sahipId,
                Ad = dto.Ad.Trim(),
                Tur = dto.Tur.Trim(),
                Irk = dto.Irk.Trim(),
                DogumTarihi = dto.DogumTarihi,
                Kilo = dto.Kilo,
                FotografUrl = string.IsNullOrWhiteSpace(dto.FotografUrl) ? null : dto.FotografUrl.Trim()
            };

            _context.EvcilHayvanlar.Add(hayvan);
            await _context.SaveChangesAsync();

            return IslemSonucuDto.Tamam("Evcil hayvan kaydı başarıyla oluşturuldu.", hayvan.Id);
        }

        public async Task<IslemSonucuDto> GuncelleAsync(int hayvanId, EvcilHayvanOlusturDto dto, string istekYapanUserId)
        {
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == hayvanId && h.SahipId == istekYapanUserId);

            if (hayvan == null)
            {
                return IslemSonucuDto.Hata("Evcil hayvan bulunamadı veya bu işlem için yetkiniz yok.");
            }

            hayvan.Ad = dto.Ad.Trim();
            hayvan.Tur = dto.Tur.Trim();
            hayvan.Irk = dto.Irk.Trim();
            hayvan.DogumTarihi = dto.DogumTarihi;
            hayvan.Kilo = dto.Kilo;
            hayvan.FotografUrl = string.IsNullOrWhiteSpace(dto.FotografUrl) ? null : dto.FotografUrl.Trim();

            await _context.SaveChangesAsync();
            return IslemSonucuDto.Tamam("Evcil hayvan bilgileri güncellendi.", hayvan.Id);
        }

        public async Task<IslemSonucuDto> SilAsync(int hayvanId, string istekYapanUserId)
        {
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == hayvanId && h.SahipId == istekYapanUserId);

            if (hayvan == null)
            {
                return IslemSonucuDto.Hata("Evcil hayvan bulunamadı veya bu işlem için yetkiniz yok.");
            }

            bool randevusuVarMi = await _context.Randevular.AnyAsync(r => r.EvcilHayvanId == hayvanId);
            if (randevusuVarMi)
            {
                return IslemSonucuDto.Hata("Bu evcil hayvana ait randevu kayıtları bulunduğu için silinemez.");
            }

            _context.EvcilHayvanlar.Remove(hayvan);
            await _context.SaveChangesAsync();

            return IslemSonucuDto.Tamam("Evcil hayvan kaydı silindi.");
        }
    }
}
