using VetKlinik.DTOs;

namespace VetKlinik.Services.Interfaces
{
    public interface IEvcilHayvanService
    {
        Task<List<EvcilHayvanListeDto>> KullanicininHayvanlariniGetirAsync(string sahipId);
        Task<EvcilHayvanListeDto?> DetayGetirAsync(int hayvanId, string istekYapanUserId, bool adminMi = false);
        Task<IslemSonucuDto> EkleAsync(EvcilHayvanOlusturDto dto, string sahipId);
        Task<IslemSonucuDto> GuncelleAsync(int hayvanId, EvcilHayvanOlusturDto dto, string istekYapanUserId);
        Task<IslemSonucuDto> SilAsync(int hayvanId, string istekYapanUserId);
    }
}