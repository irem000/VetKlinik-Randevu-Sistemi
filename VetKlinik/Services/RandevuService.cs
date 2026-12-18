using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Helpers;
using VetKlinik.Services.Interfaces;

namespace VetKlinik.Services
{
    public class RandevuService : IRandevuService
    {
        private readonly VetKlinikDbContext _context;

        public RandevuService(VetKlinikDbContext context)
        {
            _context = context;
        }

        public async Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih)
        {
            var hizmet = await _context.Hizmetler.FirstOrDefaultAsync(h => h.Id == hizmetId);
            if (hizmet == null)
            {
                return new List<UygunSaatDto>();
            }

            var gun = tarih.DayOfWeek;

            var veterinerler = await _context.Veterinerler
                .Include(v => v.Klinik)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();

            var musaitlikler = await _context.VeterinerMusaitlikleri
                .Where(m => m.Gun == gun && m.AktifMi)
                .ToListAsync();

            var gunBaslangicUtc = DateTime.SpecifyKind(tarih.ToDateTime(TimeOnly.MinValue), DateTimeKind.Local).ToUniversalTime();
            var gunBitisUtc = DateTime.SpecifyKind(tarih.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Local).ToUniversalTime();

            var gununRandevulari = await _context.Randevular
                .Where(r => r.Durum != RandevuDurumu.Reddedildi
                            && r.BaslangicZamani < gunBitisUtc
                            && r.BitisZamani > gunBaslangicUtc)
                .ToListAsync();

            var sonuc = new List<UygunSaatDto>();

            foreach (var vet in veterinerler)
            {
                var vetMusaitlikleri = musaitlikler
                    .Where(m => m.VeterinerId == vet.Id)
                    .OrderBy(m => m.BaslangicSaati)
                    .ToList();

                if (vetMusaitlikleri.Count == 0)
                {
                    continue;
                }

                var vetAraliklari = gununRandevulari
                    .Where(r => r.VeterinerId == vet.Id)
                    .Select(r => new ZamanAraligi(
                        r.BaslangicZamani.ToLocalTime(),
                        r.BitisZamani.ToLocalTime()))
                    .ToList();

                var musaitSaatler = vetMusaitlikleri
                    .SelectMany(aralik => RandevuCakismaHelper.MusaitSaatleriHesapla(
                        tarih,
                        aralik.BaslangicSaati,
                        aralik.BitisSaati,
                        hizmet.SureDakika,
                        vetAraliklari))
                    .Distinct()
                    .OrderBy(s => s)
                    .ToList();

                if (musaitSaatler.Count > 0)
                {
                    sonuc.Add(new UygunSaatDto
                    {
                        VeterinerId = vet.Id,
                        VeterinerAdi = vet.AdSoyad,
                        UzmanlikAlani = vet.Uzmanlik,
                        MusaitSaatler = musaitSaatler
                    });
                }
            }

            return sonuc;
        }

        public async Task<IslemSonucuDto> RandevuOlusturAsync(RandevuOlusturDto dto, string sahipId)
        {
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == dto.EvcilHayvanId && h.SahipId == sahipId);

            if (hayvan == null)
            {
                return IslemSonucuDto.Hata("Seçilen evcil hayvan size ait değil veya bulunamadı.");
            }

            var hizmet = await _context.Hizmetler.FirstOrDefaultAsync(h => h.Id == dto.HizmetId);
            if (hizmet == null)
            {
                return IslemSonucuDto.Hata("Seçilen hizmet bulunamadı.");
            }

            var veteriner = await _context.Veterinerler
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(v => v.Id == dto.VeterinerId);

            if (veteriner == null)
            {
                return IslemSonucuDto.Hata("Seçilen veteriner hekim bulunamadı.");
            }

            var baslangicLocal = dto.BaslangicZamani.Kind == DateTimeKind.Utc
                ? dto.BaslangicZamani.ToLocalTime()
                : DateTime.SpecifyKind(dto.BaslangicZamani, DateTimeKind.Local);
            var bitisLocal = baslangicLocal.AddMinutes(hizmet.SureDakika);

            if (baslangicLocal <= DateTime.Now)
            {
                return IslemSonucuDto.Hata("Geçmiş bir tarih veya saat için randevu oluşturulamaz.");
            }

            var tarih = DateOnly.FromDateTime(baslangicLocal);
            var gun = tarih.DayOfWeek;
            var basSaat = TimeOnly.FromDateTime(baslangicLocal);
            var bitSaat = TimeOnly.FromDateTime(bitisLocal);

            // Hekimin o günkü müsaitlik aralıklarını kontrol et
            var gununAraliklari = await _context.VeterinerMusaitlikleri
                .Where(m => m.VeterinerId == veteriner.Id && m.Gun == gun && m.AktifMi)
                .OrderBy(m => m.BaslangicSaati)
                .ToListAsync();

            if (gununAraliklari.Count == 0)
            {
                return IslemSonucuDto.Hata($"{veteriner.AdSoyad} seçilen günde çalışmamaktadır.");
            }

            bool musaitlikIcindeMi = bitisLocal.Date == baslangicLocal.Date &&
                gununAraliklari.Any(m => basSaat >= m.BaslangicSaati && bitSaat <= m.BitisSaati);

            if (!musaitlikIcindeMi)
            {
                var aralikMetni = string.Join(", ",
                    gununAraliklari.Select(a => $"{a.BaslangicSaati:HH:mm}-{a.BitisSaati:HH:mm}"));
                return IslemSonucuDto.Hata(
                    $"{veteriner.AdSoyad} bu günde yalnızca {aralikMetni} saatleri arasında müsait (hizmet süresi: {hizmet.SureDakika} dk).");
            }

            var gunBaslangicUtc = DateTime.SpecifyKind(tarih.ToDateTime(TimeOnly.MinValue), DateTimeKind.Local).ToUniversalTime();
            var gunBitisUtc = DateTime.SpecifyKind(tarih.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Local).ToUniversalTime();

            var mevcutRandevular = await _context.Randevular
                .Where(r => r.VeterinerId == veteriner.Id
                            && r.Durum != RandevuDurumu.Reddedildi
                            && r.BaslangicZamani < gunBitisUtc
                            && r.BitisZamani > gunBaslangicUtc)
                .ToListAsync();

            var araliklar = mevcutRandevular
                .Select(r => new ZamanAraligi(r.BaslangicZamani.ToLocalTime(), r.BitisZamani.ToLocalTime()));

            if (RandevuCakismaHelper.CakismaVarMi(baslangicLocal, bitisLocal, araliklar))
            {
                var cakisan = mevcutRandevular.FirstOrDefault(r =>
                    baslangicLocal < r.BitisZamani.ToLocalTime() &&
                    bitisLocal > r.BaslangicZamani.ToLocalTime());

                var detay = cakisan != null
                    ? $" ({cakisan.BaslangicZamani.ToLocalTime():HH:mm}-{cakisan.BitisZamani.ToLocalTime():HH:mm})"
                    : string.Empty;

                return IslemSonucuDto.Hata(
                    $"Seçilen veteriner hekimin bu saat aralığında{detay} başka bir randevusu bulunuyor.");
            }

            var randevu = new Randevu
            {
                EvcilHayvanId = hayvan.Id,
                VeterinerId = veteriner.Id,
                HizmetId = hizmet.Id,
                BaslangicZamani = baslangicLocal.ToUniversalTime(),
                BitisZamani = bitisLocal.ToUniversalTime(),
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor
            };

            _context.Randevular.Add(randevu);
            await _context.SaveChangesAsync();

            return IslemSonucuDto.Tamam("Randevu talebiniz oluşturuldu.", randevu.Id);
        }

        public async Task<List<RandevuListeDto>> KullaniciRandevulariniGetirAsync(string sahipId)
        {
            return await (from r in _context.Randevular
                          join h in _context.EvcilHayvanlar on r.EvcilHayvanId equals h.Id
                          join v in _context.Veterinerler on r.VeterinerId equals v.Id
                          join hz in _context.Hizmetler on r.HizmetId equals hz.Id
                          join u in _context.Users on h.SahipId equals u.Id
                          where h.SahipId == sahipId
                          orderby r.BaslangicZamani descending
                          select new RandevuListeDto
                          {
                              Id = r.Id,
                              EvcilHayvanAdi = h.Ad,
                              SahipAdi = string.IsNullOrWhiteSpace(u.FullName) ? (u.Email ?? "") : u.FullName,
                              VeterinerAdi = v.AdSoyad,
                              HizmetAdi = hz.Ad,
                              BaslangicZamani = r.BaslangicZamani.ToLocalTime(),
                              BitisZamani = r.BitisZamani.ToLocalTime(),
                              Ucret = r.Ucret,
                              Durum = r.Durum,
                              MuayeneNotu = r.MuayeneNotu
                          }).ToListAsync();
        }

        public async Task<List<RandevuListeDto>> VeterinerRandevulariniGetirAsync(string veterinerUserId)
        {
            var kullanici = await _context.Users.FirstOrDefaultAsync(u => u.Id == veterinerUserId);
            int? eslesenVetId = null;

            if (kullanici != null && !string.IsNullOrWhiteSpace(kullanici.FullName))
            {
                var vet = await _context.Veterinerler
                    .FirstOrDefaultAsync(v => v.AdSoyad.ToLower() == kullanici.FullName.Trim().ToLower());
                eslesenVetId = vet?.Id;
            }

            var query = from r in _context.Randevular
                        join h in _context.EvcilHayvanlar on r.EvcilHayvanId equals h.Id
                        join v in _context.Veterinerler on r.VeterinerId equals v.Id
                        join hz in _context.Hizmetler on r.HizmetId equals hz.Id
                        join u in _context.Users on h.SahipId equals u.Id
                        where !eslesenVetId.HasValue || r.VeterinerId == eslesenVetId.Value
                        orderby r.BaslangicZamani descending
                        select new RandevuListeDto
                        {
                            Id = r.Id,
                            EvcilHayvanAdi = h.Ad,
                            SahipAdi = string.IsNullOrWhiteSpace(u.FullName) ? (u.Email ?? "") : u.FullName,
                            VeterinerAdi = v.AdSoyad,
                            HizmetAdi = hz.Ad,
                            BaslangicZamani = r.BaslangicZamani.ToLocalTime(),
                            BitisZamani = r.BitisZamani.ToLocalTime(),
                            Ucret = r.Ucret,
                            Durum = r.Durum,
                            MuayeneNotu = r.MuayeneNotu
                        };

            return await query.ToListAsync();
        }

        public async Task<IslemSonucuDto> DurumGuncelleAsync(int randevuId, bool onayla, string istekYapanUserId, bool adminMi = false)
        {
            var randevu = await _context.Randevular.FirstOrDefaultAsync(r => r.Id == randevuId);
            if (randevu == null)
            {
                return IslemSonucuDto.Hata("Randevu kaydı bulunamadı.");
            }

            if (!adminMi)
            {
                var kullanici = await _context.Users.FirstOrDefaultAsync(u => u.Id == istekYapanUserId);
                var veteriner = await _context.Veterinerler.FirstOrDefaultAsync(v => v.Id == randevu.VeterinerId);

                if (kullanici == null || veteriner == null ||
                    string.IsNullOrWhiteSpace(kullanici.FullName) ||
                    !string.Equals(veteriner.AdSoyad.Trim(), kullanici.FullName.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return IslemSonucuDto.Hata("Bu randevuyu yalnızca ilgili veteriner hekim veya Admin güncelleyebilir.");
                }
            }

            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                return IslemSonucuDto.Hata("Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir veya reddedilebilir.");
            }

            randevu.Durum = onayla ? RandevuDurumu.Onaylandi : RandevuDurumu.Reddedildi;
            await _context.SaveChangesAsync();

            return IslemSonucuDto.Tamam(onayla ? "Randevu onaylandı." : "Randevu reddedildi.", randevu.Id);
        }

        public async Task<IslemSonucuDto> MuayeneTamamlaAsync(int randevuId, string muayeneNotu, string veterinerUserId)
        {
            var randevu = await _context.Randevular
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == randevuId);

            if (randevu == null)
            {
                return IslemSonucuDto.Hata("Randevu kaydı bulunamadı.");
            }

            var kullanici = await _context.Users.FirstOrDefaultAsync(u => u.Id == veterinerUserId);
            if (kullanici != null && !string.IsNullOrWhiteSpace(kullanici.FullName))
            {
                var vet = await _context.Veterinerler
                    .FirstOrDefaultAsync(v => v.AdSoyad.ToLower() == kullanici.FullName.Trim().ToLower());
                if (vet != null && randevu.VeterinerId != vet.Id)
                {
                    return IslemSonucuDto.Hata("Yalnızca kendi randevularınız için muayene notu girebilirsiniz.");
                }
            }

            if (randevu.Durum == RandevuDurumu.Reddedildi)
            {
                return IslemSonucuDto.Hata("Reddedilmiş bir randevu tamamlanamaz.");
            }

            randevu.MuayeneNotu = muayeneNotu.Trim();
            randevu.Durum = RandevuDurumu.Tamamlandi;

            // Tamamlanan hizmet bir aşı uygulamasıysa Aşı Takvimi tablosuna da otomatik kayıt ekle
            if (randevu.Hizmet != null &&
                randevu.Hizmet.Ad.Contains("Aşı", StringComparison.OrdinalIgnoreCase))
            {
                var yapildigiTarih = DateOnly.FromDateTime(randevu.BaslangicZamani.ToLocalTime());
                var notMetni = string.IsNullOrWhiteSpace(muayeneNotu)
                    ? "Randevu muayenesi sırasında otomatik işlendi."
                    : muayeneNotu.Trim();

                if (notMetni.Length > 250)
                {
                    notMetni = notMetni[..250];
                }

                _context.AsiKayitlari.Add(new AsiKaydi
                {
                    EvcilHayvanId = randevu.EvcilHayvanId,
                    AsiAdi = randevu.Hizmet.Ad,
                    YapildigiTarih = yapildigiTarih,
                    SonrakiDozTarihi = yapildigiTarih.AddYears(1),
                    Notlar = notMetni
                });
            }

            await _context.SaveChangesAsync();
            return IslemSonucuDto.Tamam("Muayene tamamlandı ve not kaydedildi.", randevu.Id);
        }

        public async Task<IslemSonucuDto> RandevuSilAsync(int randevuId, string sahipId)
        {
            var randevu = await (from r in _context.Randevular
                                 join h in _context.EvcilHayvanlar on r.EvcilHayvanId equals h.Id
                                 where r.Id == randevuId && h.SahipId == sahipId
                                 select r).FirstOrDefaultAsync();

            if (randevu == null)
            {
                return IslemSonucuDto.Hata("Randevu bulunamadı veya bu işlem için yetkiniz yok.");
            }

            if (randevu.Durum == RandevuDurumu.Tamamlandi)
            {
                return IslemSonucuDto.Hata("Tamamlanmış muayene randevuları silinemez.");
            }

            _context.Randevular.Remove(randevu);
            await _context.SaveChangesAsync();

            return IslemSonucuDto.Tamam("Randevunuz iptal edildi ve silindi.");
        }
    }
}
