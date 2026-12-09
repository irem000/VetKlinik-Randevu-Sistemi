namespace VetKlinik.Services.Helpers
{
    public record ZamanAraligi(DateTime Baslangic, DateTime Bitis);

    public static class RandevuCakismaHelper
    {
        /// <summary>
        /// Randevu baslangic ve bitis saatlerinin klinigin acilis-kapanis saatleri icinde olup olmadigini kontrol eder.
        /// </summary>
        public static bool CalismaSaatleriIcindeMi(
            DateTime baslangic,
            DateTime bitis,
            TimeOnly acilisSaati,
            TimeOnly kapanisSaati)
        {
            if (baslangic.Date != bitis.Date)
                return false;

            var randevuBaslangicSaati = TimeOnly.FromDateTime(baslangic);
            var randevuBitisSaati = TimeOnly.FromDateTime(bitis);

            return randevuBaslangicSaati >= acilisSaati && randevuBitisSaati <= kapanisSaati;
        }

        /// <summary>
        /// Yeni randevu araliginin [yeniBaslangic, yeniBitis) mevcut aktif randevularla kesisip kesismedigini kontrol eder.
        /// </summary>
        public static bool CakismaVarMi(
            DateTime yeniBaslangic,
            DateTime yeniBitis,
            IEnumerable<ZamanAraligi> mevcutRandevular)
        {
            return mevcutRandevular.Any(mevcut =>
                yeniBaslangic < mevcut.Bitis && yeniBitis > mevcut.Baslangic);
        }

        /// <summary>
        /// Belirli bir tarih icin klinigin calisma saatleri ve mevcut randevulara gore uygun saat dilimlerini (HH:mm) uretir.
        /// </summary>
        public static List<string> MusaitSaatleriHesapla(
            DateOnly tarih,
            TimeOnly acilisSaati,
            TimeOnly kapanisSaati,
            int hizmetSuresiDakika,
            IEnumerable<ZamanAraligi> mevcutRandevular,
            int adimDakika = 30)
        {
            var uygunSaatler = new List<string>();

            if (hizmetSuresiDakika <= 0 || adimDakika <= 0)
                return uygunSaatler;

            var aktifRandevuListesi = mevcutRandevular.ToList();
            var simdi = DateTime.Now;

            var slotBaslangic = tarih.ToDateTime(acilisSaati);
            var gunSonu = tarih.ToDateTime(kapanisSaati);

            while (slotBaslangic.AddMinutes(hizmetSuresiDakika) <= gunSonu)
            {
                var slotBitis = slotBaslangic.AddMinutes(hizmetSuresiDakika);

                bool gecmisSaatMi = slotBaslangic <= simdi;
                bool cakismaVar = CakismaVarMi(slotBaslangic, slotBitis, aktifRandevuListesi);

                if (!gecmisSaatMi && !cakismaVar)
                {
                    uygunSaatler.Add(slotBaslangic.ToString("HH:mm"));
                }

                slotBaslangic = slotBaslangic.AddMinutes(adimDakika);
            }

            return uygunSaatler;
        }
    }
}