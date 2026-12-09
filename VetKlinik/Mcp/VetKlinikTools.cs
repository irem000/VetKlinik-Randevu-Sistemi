using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Security.Claims;
using System.Text.Json;
using VetKlinik.DTOs;
using VetKlinik.Services.Interfaces;

namespace VetKlinik.Mcp
{
    [McpServerToolType]
    public class VetKlinikTools
    {
        private readonly IRandevuService _randevuService;
        private readonly IAsiKaydiService _asiKaydiService;
        private readonly IEvcilHayvanService _evcilHayvanService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            WriteIndented = true
        };

        public VetKlinikTools(
            IRandevuService randevuService,
            IAsiKaydiService asiKaydiService,
            IEvcilHayvanService evcilHayvanService,
            IHttpContextAccessor httpContextAccessor)
        {
            _randevuService = randevuService;
            _asiKaydiService = asiKaydiService;
            _evcilHayvanService = evcilHayvanService;
            _httpContextAccessor = httpContextAccessor;
        }

        private string? AktifKullaniciIdGetir()
        {
            return _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        [McpServerTool]
        [Description("Belirli bir hizmet ve tarih (YYYY-AA-GG) icin musait olan veteriner hekimleri ve bos randevu saatlerini listeler.")]
        public async Task<string> uygun_saatler(
            [Description("Hizmet ID numarasi")] int hizmetId,
            [Description("Tarih (Orn: 2026-12-15)")] string tarih)
        {
            if (string.IsNullOrWhiteSpace(AktifKullaniciIdGetir()))
                return "Yetkisiz erisim: Lutfen gecerli bir kullanici tokeni ile baglanin.";

            if (!DateOnly.TryParse(tarih, out var secilenTarih))
                return "Gecersiz tarih formati. Lutfen YYYY-AA-GG (orn: 2026-12-15) formatinda giriniz.";

            var sonuc = await _randevuService.UygunSaatleriGetirAsync(hizmetId, secilenTarih);

            if (sonuc.Count == 0)
                return $"{secilenTarih:dd.MM.yyyy} tarihinde bu hizmet icin musait hekim veya bos saat bulunamadi.";

            return JsonSerializer.Serialize(sonuc, _jsonOptions);
        }

        [McpServerTool]
        [Description("Giris yapmis hayvan sahibinin belirtilen evcil hayvanina ait gecmis ve yaklasan asi takvimini getirir.")]
        public async Task<string> asi_takvimi(
            [Description("Evcil hayvanin adi (Orn: Pamuk)")] string hayvanAdi)
        {
            var kullaniciId = AktifKullaniciIdGetir();
            if (string.IsNullOrWhiteSpace(kullaniciId))
                return "Yetkisiz erisim: Lutfen gecerli bir kullanici tokeni ile baglanin.";

            if (string.IsNullOrWhiteSpace(hayvanAdi))
                return "Lutfen asi takvimini sorgulamak istediginiz evcil hayvanin adini belirtin.";

            var asilar = await _asiKaydiService.HayvanAdiIleAsiTakvimiGetirAsync(hayvanAdi.Trim(), kullaniciId);

            if (asilar.Count == 0)
                return $"Size ait '{hayvanAdi}' isimli evcil hayvan veya bu hayvana ait asi kaydi bulunamadi.";

            return JsonSerializer.Serialize(asilar, _jsonOptions);
        }

        [McpServerTool]
        [Description("Giris yapmis hayvan sahibinin evcil hayvani icin 'Bekliyor' durumunda yeni randevu olusturur; cakisma varsa nedenini aciklar.")]
        public async Task<string> randevu_olustur(
            [Description("Evcil hayvan ID numarasi")] int evcilHayvanId,
            [Description("Hizmet ID numarasi")] int hizmetId,
            [Description("Veteriner hekim ID numarasi")] int veterinerId,
            [Description("Randevu baslangic tarih ve saati (Orn: 2026-12-15T14:00:00)")] string tarihSaat)
        {
            var kullaniciId = AktifKullaniciIdGetir();
            if (string.IsNullOrWhiteSpace(kullaniciId))
                return "Yetkisiz erisim: Lutfen gecerli bir kullanici tokeni ile baglanin.";

            if (!DateTime.TryParse(tarihSaat, out var baslangic))
                return "Gecersiz tarih/saat formati. Lutfen YYYY-AA-GGTHH:mm:ss (orn: 2026-12-15T14:00:00) formatinda giriniz.";

            // Guvenlik (IDOR) kontrolu: Kullanici yalnizca kendi evcil hayvani adina randevu acabilir
            var hayvan = await _evcilHayvanService.DetayGetirAsync(evcilHayvanId, kullaniciId);
            if (hayvan == null)
                return "Islem reddedildi: Secilen evcil hayvan bulunamadi veya bu hayvan size ait degil.";

            var dto = new RandevuOlusturDto
            {
                EvcilHayvanId = evcilHayvanId,
                HizmetId = hizmetId,
                VeterinerId = veterinerId,
                BaslangicZamani = baslangic
            };

            var sonuc = await _randevuService.RandevuOlusturAsync(dto, kullaniciId);
            return sonuc.Mesaj;
        }
    }
}