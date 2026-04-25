using ClinicApp.Domain.Entities;

namespace ClinicApp.Business.Services;

public interface IDoctorService
{
    Task<IEnumerable<Doctor>> GetAllAsync();
    Task<Doctor> GetByIdAsync(int id);
    Task<Doctor?> GetByUserIdAsync(int userId);
    Task<Doctor> CreateAsync(Doctor doctor, string login, string password);
    Task UpdateAsync(Doctor doctor);
    Task DeleteAsync(int id);
}
