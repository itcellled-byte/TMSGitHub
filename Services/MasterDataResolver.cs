using TMS.Web.Repositories;

namespace TMS.Web.Services
{
    public interface IMasterDataResolver
    {
        Task<string> GetDistrictNameAsync(int districtId);
        Task<string> GetTalukaNameAsync(int talukaId);
        Task<string> GetOfficeNameAsync(int officeId);
    }

    public class MasterDataResolver : IMasterDataResolver
    {
        private readonly IMasterRepository _masterRepository;
        public MasterDataResolver(IMasterRepository masterRepository) { _masterRepository = masterRepository; }

        public async Task<string> GetDistrictNameAsync(int districtId)
        {
            var districts = await _masterRepository.GetDistrictsAsync();
            return districts.FirstOrDefault(d => d.DistrictId == districtId)?.DistrictName ?? "—";
        }

        public async Task<string> GetTalukaNameAsync(int talukaId)
        {
            var talukas = await _masterRepository.GetTalukasAsync();
            return talukas.FirstOrDefault(t => t.TalukaId == talukaId)?.TalukaName ?? "—";
        }

        public async Task<string> GetOfficeNameAsync(int officeId)
        {
            var offices = await _masterRepository.GetOfficesAsync();
            return offices.FirstOrDefault(o => o.OfficeId == officeId)?.OfficeName ?? "—";
        }
    }
}
