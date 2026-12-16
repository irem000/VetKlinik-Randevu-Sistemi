using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers
{
    [Route("[controller]")]
    public class AsistanController : Controller
    {
        private readonly VetKlinikDbContext _context;

        public AsistanController(VetKlinikDbContext context)
        {
            _context = context;
        }

        public class SoruIstegi
        {
            public string Mesaj { get; set; } = string.Empty;
        }

        private bool IsClinicStaff()
        {
            if (User?.Identity?.IsAuthenticated != true)
                return false;

            var email = User.FindFirstValue(ClaimTypes.Email)
                        ?? User.Identity.Name
                        ?? string.Empty;

            return email.Contains("@vetklinik", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsOwnedByUser(EvcilHayvan hayvan, string? userId, string? email)
        {
            if (!string.IsNullOrWhiteSpace(userId) &&
                !string.IsNullOrWhiteSpace(hayvan.SahipId) &&
                string.Equals(hayvan.SahipId, userId, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (!string.IsNullOrWhiteSpace(email) &&
                !string.IsNullOrWhiteSpace(hayvan.Sahip?.Email) &&
                string.Equals(hayvan.Sahip.Email, email, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }

        [HttpPost("Sor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sor([FromBody] SoruIstegi? istek)
        {
            var mesaj = (istek?.Mesaj ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(mesaj))
            {
                return Json(new { cevap = "Lütfen bir soru yazın veya klinik adını girin." });
            }
            var kucuk = mesaj.ToLowerInvariant();
            bool girisYapildi = User?.Identity?.IsAuthenticated == true;
            bool isStaff = IsClinicStaff();
            string? userId = User?.FindFirstValue(ClaimTypes.NameIdentifier);
            string? email = User?.FindFirstValue(ClaimTypes.Email) ?? User?.Identity?.Name;

            // 1. Klinik adı / adres / yol tarifi (navigasyon)
            var klinikler = await _context.Klinikler.ToListAsync();
            var eslesenKlinik = klinikler.FirstOrDefault(k =>
                !string.IsNullOrWhiteSpace(k.Ad) && kucuk.Contains(k.Ad.ToLowerInvariant()));

            if (eslesenKlinik != null || kucuk.Contains("klinik") || kucuk.Contains("nerede") ||
                kucuk.Contains("adres") || kucuk.Contains("yol") || kucuk.Contains("harita"))
            {
                if (eslesenKlinik != null)
                {
                    var hedef = Uri.EscapeDataString($"{eslesenKlinik.Ad} {eslesenKlinik.Adres}".Trim());
                    var mapsUrl = $"https://www.google.com/maps/dir/?api=1&destination={hedef}";
                    return Json(new
                    {
                        cevap = $"{eslesenKlinik.Ad} — Adres: {eslesenKlinik.Adres}",
                        linkUrl = mapsUrl,
                        linkMetni = "Google Haritalar'da Yol Tarifi Aç"
                    });
                }

                if (klinikler.Any())
                {
                    var liste = string.Join(" | ", klinikler.Select(k => $"{k.Ad} ({k.Adres})"));
                    return Json(new { cevap = $"Kayıtlı kliniklerimiz: {liste}. Yol tarifi için klinik adını yazabilirsin." });
                }
            }

            // 2. Doktorlar için "bugün yapılacaklar" / bugünkü randevular (saat saat)
            if (kucuk.Contains("bugün yapılacak") || kucuk.Contains("bugun yapilacak") ||
                kucuk.Contains("bugünkü randevu") || kucuk.Contains("bugunku randevu") ||
                kucuk.Contains("bugün randevu") || kucuk.Contains("bugun randevu"))
            {
                if (!isStaff)
                {
                    return Json(new { cevap = "Günlük klinik iş listesi ve bugünkü randevular yalnızca @vetklinik çalışanlarına açıktır." });
                }

                var bugunkuRandevular = await _context.Set<Randevu>()
                    .Include(r => r.EvcilHayvan)
                    .Include(r => r.Veteriner)
                    .Include(r => r.Hizmet)
                    .Where(r => r.BaslangicZamani.Date == DateTime.Today && r.Durum != RandevuDurumu.Reddedildi)
                    .OrderBy(r => r.BaslangicZamani)
                    .ToListAsync();

                if (!bugunkuRandevular.Any())
                {
                    return Json(new { cevap = $"Bugün ({DateTime.Today:dd.MM.yyyy}) için kayıtlı randevu bulunmuyor." });
                }

                var satirlar = bugunkuRandevular.Select(r =>
                {
                    var saatAraligi = r.BitisZamani > r.BaslangicZamani
                        ? $"{r.BaslangicZamani:HH:mm} - {r.BitisZamani:HH:mm}"
                        : $"{r.BaslangicZamani:HH:mm}";
                    var hayvanAdi = r.EvcilHayvan?.Ad ?? $"Hayvan #{r.EvcilHayvanId}";
                    var tur = !string.IsNullOrWhiteSpace(r.EvcilHayvan?.Tur) ? $" ({r.EvcilHayvan.Tur})" : "";
                    var vetAdi = r.Veteriner?.AdSoyad ?? $"Veteriner #{r.VeterinerId}";
                    var hizmetAdi = r.Hizmet?.Ad ?? "Muayene/Hizmet";

                    return $"{saatAraligi} → {hayvanAdi}{tur} | Hizmet: {hizmetAdi} | Hekim: {vetAdi} | Durum: {r.Durum}";
                });

                return Json(new { cevap = $"Bugün ({DateTime.Today:dd.MM.yyyy}) yapılacak randevular:\n" + string.Join("\n", satirlar) });
            }

            // 3. Evcil hayvan / kilo / aşı / isimle arama
            var tumHayvanlar = await _context.Set<EvcilHayvan>()
                .Include(h => h.Sahip)
                .Include(h => h.AsiKayitlari)
                .ToListAsync();

            var hayvanIsimEslesmeleri = tumHayvanlar
                .Where(h => !string.IsNullOrWhiteSpace(h.Ad) && h.Ad.Length >= 2 &&
                             kucuk.Contains(h.Ad.ToLowerInvariant()))
                .ToList();

            bool tumHayvanlarIstendi = kucuk.Contains("tüm hayvan") || kucuk.Contains("tum hayvan") ||
                                      kucuk.Contains("bütün hayvan") || kucuk.Contains("butun hayvan");

            bool hayvanSorusuMu = tumHayvanlarIstendi || hayvanIsimEslesmeleri.Any() ||
                                  kucuk.Contains("kedi") || kucuk.Contains("köpek") || kucuk.Contains("kopek") ||
                                  kucuk.Contains("hayvan") || kucuk.Contains("kilo") || kucuk.Contains("aşı") ||
                                  kucuk.Contains("asi") || kucuk.Contains("parazit");

            if (hayvanSorusuMu)
            {
                if (!girisYapildi)
                {
                    return Json(new
                    {
                        cevap = "Evcil hayvan kayıtlarına erişmek için giriş yapmalısın. Kedi ve köpeklerde parazit ve aşı uygulamaları veteriner hekim takvimine göre planlanır."
                    });
                }

                List<EvcilHayvan> erisilebilirHayvanlar;

                if (isStaff)
                {
                    if (tumHayvanlarIstendi)
                    {
                        erisilebilirHayvanlar = tumHayvanlar;
                    }
                    else if (hayvanIsimEslesmeleri.Any())
                    {
                        erisilebilirHayvanlar = hayvanIsimEslesmeleri;
                    }
                    else
                    {
                        return Json(new
                        {
                            cevap = "Hekim yetkinle belirli bir hayvanın adını yazabilir (örn: 'pamuk') veya 'tüm hayvanlar' diyerek kayıtlı tüm hayvanları listeleyebilirsin."
                        });
                    }
                }
                else
                {
                    var kendiHayvanlarim = tumHayvanlar.Where(h => IsOwnedByUser(h, userId, email)).ToList();

                    if (hayvanIsimEslesmeleri.Any())
                    {
                        erisilebilirHayvanlar = hayvanIsimEslesmeleri
                            .Where(h => IsOwnedByUser(h, userId, email))
                            .ToList();

                        if (!erisilebilirHayvanlar.Any())
                        {
                            return Json(new { cevap = "Bu isimde sana ait kayıtlı bir evcil hayvan bulunamadı." });
                        }
                    }
                    else
                    {
                        erisilebilirHayvanlar = kendiHayvanlarim;
                    }
                }

                if (!erisilebilirHayvanlar.Any())
                {
                    return Json(new { cevap = "Görüntülenebilecek kayıtlı evcil hayvan bulunamadı." });
                }

                var ozetler = erisilebilirHayvanlar.Select(h =>
                {
                    var asiSayisi = h.AsiKayitlari?.Count ?? 0;
                    var tur = (h.Tur ?? "").ToLowerInvariant();
                    var parazitNotu = tur.Contains("kedi") || tur.Contains("köpek") || tur.Contains("kopek")
                        ? "Parazit takibi: veteriner planına göre düzenli"
                        : "Aşı/parazit planı: hekim kontrolünde";

                    return $"{h.Ad} ({h.Tur}, {h.Irk}, Kilo: {h.Kilo} kg, Kayıtlı Aşı: {asiSayisi}) — {parazitNotu}";
                });

                return Json(new { cevap = string.Join(" | ", ozetler) });
            }

            // 4. Veteriner / doktor müsaitlik / randevu boşluk sorusu
            if (kucuk.Contains("dr") || kucuk.Contains("doktor") || kucuk.Contains("veteriner") ||
                kucuk.Contains("boşluk") || kucuk.Contains("bosluk") || kucuk.Contains("müsait") ||
                kucuk.Contains("musait") || kucuk.Contains("randevu"))
            {
                var veterinerler = await _context.Set<Veteriner>().ToListAsync();
                var randevular = await _context.Set<Randevu>().ToListAsync();

                if (veterinerler.Any())
                {
                    var seciliVet = veterinerler.FirstOrDefault(v =>
                        !string.IsNullOrWhiteSpace(v.AdSoyad) &&
                        kucuk.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                             .Any(kelime => kelime.Length >= 3 && v.AdSoyad.ToLowerInvariant().Contains(kelime)));

                    var hedefListe = seciliVet != null ? new List<Veteriner> { seciliVet } : veterinerler;

                    var satirlar = hedefListe.Select(v =>
                    {
                        var aktifRandevuSayisi = randevular.Count(r =>
                            r.VeterinerId == v.Id &&
                            r.BaslangicZamani >= DateTime.Today &&
                            r.Durum != RandevuDurumu.Reddedildi);

                        return $"{v.AdSoyad} (Bugünden itibaren aktif randevu: {aktifRandevuSayisi} adet — müsait saatleri Randevularım / Randevu Al ekranından kontrol edebilirsin)";
                    });

                    return Json(new { cevap = string.Join(" | ", satirlar) });
                }
            }

            // 5. Hizmetler
            if (kucuk.Contains("hizmet") || kucuk.Contains("ücret") || kucuk.Contains("ucret") || kucuk.Contains("fiyat"))
            {
                var hizmetler = await _context.Hizmetler.ToListAsync();
                if (hizmetler.Any())
                {
                    var hListe = string.Join(", ", hizmetler.Select(h => $"{h.Ad} ({h.Ucret:N2} ₺, {h.SureDakika} dk)"));
                    return Json(new { cevap = $"Hizmetlerimiz: {hListe}" });
                }
            }

            return Json(new
            {
                cevap = isStaff
                    ? "Hekim yetkinle 'bugün yapılacaklar', 'tüm hayvanlar' veya bir hayvan adını sorabilir; klinik yol tarifi alabilirsin."
                    : girisYapildi
                        ? "Kendi hayvanlarının adını/kilosunu, doktor müsaitliğini, hizmetleri veya klinik yol tarifini sorabilirsin."
                        : "Klinik adres/yol tarifi, veteriner bilgisi, hizmetler veya genel aşı/parazit bilgisi sorabilirsin. Kendi hayvan bilgilerin için giriş yapmalısın."
            });
        }
    }
}// Rol bazli erisim ve yanit akisi notu
