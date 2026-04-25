using ClinicApp.Domain.Entities;

namespace ClinicApp.Business.Services;

public interface IServiceService
{
    Task<IEnumerable<MedicalService>> GetAllAsync();
    Task<IEnumerable<MedicalService>> GetActiveAsync();
    Task<MedicalService> GetByIdAsync(int id);
    Task<MedicalService> CreateAsync(MedicalService service);
    Task UpdateAsync(MedicalService service);
    Task DeleteAsync(int id);
}
