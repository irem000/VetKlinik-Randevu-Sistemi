using VetKlinik.DTOs;

namespace VetKlinik.Services.Interfaces
{
    public interface IAsiKaydiService
    {
        Task<List<AsiTakvimiDto>> HayvanAsiTakvimiGetirAsync(int hayvanId, string istekYapanUserId, bool yetkiliMi = false);
        Task<List<AsiTakvimiDto>> HayvanAdiIleAsiTakvimiGetirAsync(string hayvanAdi, string sahipId);
        Task<IslemSonucuDto> AsiKaydiEkleAsync(AsiKaydiOlusturDto dto, string veterinerUserId);
    }
}