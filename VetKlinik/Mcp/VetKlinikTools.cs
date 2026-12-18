using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Security.Claims;
using System.Text.Encodings.Web;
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
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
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
        [Description("Belirli bir hizmet ve tarih (YYYY-AA-GG) için müsait olan veteriner hekimleri ve boş randevu saatlerini listeler.")]
        public async Task<string> uygun_saatler(
            [Description("Hizmet ID numarası")] int hizmetId,
            [Description("Tarih (Örn: 2026-12-21)")] string tarih)
        {
            if (string.IsNullOrWhiteSpace(AktifKullaniciIdGetir()))
                return "Yetkisiz erişim: Lütfen oturum açarak veya geçerli bir kullanıcı kimliğiyle bağlanın.";

            if (!DateOnly.TryParse(tarih, out var secilenTarih))
                return "Geçersiz tarih formatı. Lütfen YYYY-AA-GG (örn: 2026-12-21) formatında giriniz.";

            if (secilenTarih < DateOnly.FromDateTime(DateTime.Today))
                return "Geçmiş bir tarih için uygun saat sorgulanamaz.";

            var sonuc = await _randevuService.UygunSaatleriGetirAsync(hizmetId, secilenTarih);

            if (sonuc.Count == 0)
                return $"{secilenTarih:dd.MM.yyyy} tarihinde bu hizmet için müsait hekim veya boş saat bulunamadı.";

            return JsonSerializer.Serialize(sonuc, _jsonOptions);
        }

        [McpServerTool]
        [Description("Giriş yapmış hayvan sahibinin belirtilen evcil hayvanına ait geçmiş ve yaklaşan aşı takvimini getirir.")]
        public async Task<string> asi_takvimi(
            [Description("Evcil hayvanın adı (Örn: Pamuk)")] string hayvanAdi)
        {
            var kullaniciId = AktifKullaniciIdGetir();
            if (string.IsNullOrWhiteSpace(kullaniciId))
                return "Yetkisiz erişim: Lütfen oturum açarak veya geçerli bir kullanıcı kimliğiyle bağlanın.";

            if (string.IsNullOrWhiteSpace(hayvanAdi))
                return "Lütfen aşı takvimini sorgulamak istediğiniz evcil hayvanın adını belirtin.";

            var asilar = await _asiKaydiService.HayvanAdiIleAsiTakvimiGetirAsync(hayvanAdi.Trim(), kullaniciId);

            if (asilar.Count == 0)
                return $"Size ait '{hayvanAdi}' isimli evcil hayvan veya bu hayvana ait aşı kaydı bulunamadı.";

            return JsonSerializer.Serialize(asilar, _jsonOptions);
        }

        [McpServerTool]
        [Description("Giriş yapmış hayvan sahibinin evcil hayvanı için 'Bekliyor' durumunda yeni randevu oluşturur; çakışma veya çalışma saati uyumsuzluğu varsa nedenini açıklar.")]
        public async Task<string> randevu_olustur(
            [Description("Evcil hayvan ID numarası")] int evcilHayvanId,
            [Description("Hizmet ID numarası")] int hizmetId,
            [Description("Veteriner hekim ID numarası")] int veterinerId,
            [Description("Randevu başlangıç tarih ve saati (Örn: 2026-12-21T14:00:00)")] string tarihSaat)
        {
            var kullaniciId = AktifKullaniciIdGetir();
            if (string.IsNullOrWhiteSpace(kullaniciId))
                return "Yetkisiz erişim: Lütfen oturum açarak veya geçerli bir kullanıcı kimliğiyle bağlanın.";

            if (!DateTime.TryParse(tarihSaat, out var baslangic))
                return "Geçersiz tarih/saat formatı. Lütfen YYYY-AA-GGTHH:mm:ss (örn: 2026-12-21T14:00:00) formatında giriniz.";

            // Güvenlik (IDOR) kontrolü: Kullanıcı yalnızca kendi evcil hayvanı adına randevu açabilir
            var hayvan = await _evcilHayvanService.DetayGetirAsync(evcilHayvanId, kullaniciId);
            if (hayvan == null)
                return "İşlem reddedildi: Seçilen evcil hayvan bulunamadı veya bu hayvan size ait değil.";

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
