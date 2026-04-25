using ClinicApp.Domain.Entities;

namespace ClinicApp.Business.Services;

public interface IVisitService
{
    Task<IEnumerable<Visit>> GetAllAsync();
    Task<IEnumerable<Visit>> GetByPatientAsync(int patientId);
    Task<IEnumerable<Visit>> GetByDoctorAsync(int doctorId);
    Task<Visit> GetByIdAsync(int id);

    /// <summary>
    /// Создаёт визит (историю) по существующей записи на приём
    /// и переводит запись в статус Completed.
    /// </summary>
    Task<Visit> CreateFromAppointmentAsync(int appointmentId, string complaints,
        string diagnosis, string? prescription, string? recommendations);

    Task UpdateAsync(Visit visit);
    Task DeleteAsync(int id);
}
