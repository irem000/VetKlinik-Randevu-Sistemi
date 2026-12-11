using VetKlinik.DTOs;

namespace VetKlinik.Services.Interfaces
{
    public interface IRandevuService
    {
        Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih);
        Task<IslemSonucuDto> RandevuOlusturAsync(RandevuOlusturDto dto, string sahipId);
        Task<List<RandevuListeDto>> KullaniciRandevulariniGetirAsync(string sahipId);
        Task<List<RandevuListeDto>> VeterinerRandevulariniGetirAsync(string veterinerUserId);
        Task<IslemSonucuDto> DurumGuncelleAsync(int randevuId, bool onayla, string istekYapanUserId, bool adminMi = false);
        Task<IslemSonucuDto> MuayeneTamamlaAsync(int randevuId, string muayeneNotu, string veterinerUserId);
        Task<IslemSonucuDto> RandevuSilAsync(int randevuId, string sahipId);
    }
}