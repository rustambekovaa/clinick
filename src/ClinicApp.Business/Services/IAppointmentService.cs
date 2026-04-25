using ClinicApp.Domain.Entities;
using ClinicApp.Domain.Enums;

namespace ClinicApp.Business.Services;

public interface IAppointmentService
{
    Task<IEnumerable<Appointment>> GetAllAsync();
    Task<IEnumerable<Appointment>> GetByDoctorAsync(int doctorId, DateTime date);
    Task<IEnumerable<Appointment>> GetByPatientAsync(int patientId);
    Task<Appointment> CreateAsync(Appointment appointment);
    Task ChangeStatusAsync(int appointmentId, AppointmentStatus newStatus);
    Task CancelAsync(int appointmentId);
}
