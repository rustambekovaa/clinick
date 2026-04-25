using ClinicApp.Business.Exceptions;
using ClinicApp.Domain.Entities;
using ClinicApp.Domain.Enums;
using ClinicApp.Domain.Interfaces;

namespace ClinicApp.Business.Services;

/// <summary>
/// Бизнес-логика записи на приём: проверка, что слот врача свободен,
/// расчёт окончания визита по длительности услуги, управление статусами.
/// </summary>
public class AppointmentService : IAppointmentService
{
    private readonly IUnitOfWork _uow;

    public AppointmentService(IUnitOfWork uow) => _uow = uow;

    public async Task<IEnumerable<Appointment>> GetAllAsync() => await _uow.Appointments.GetAllAsync();

    public async Task<IEnumerable<Appointment>> GetByDoctorAsync(int doctorId, DateTime date)
    {
        var dayStart = date.Date;
        var dayEnd = dayStart.AddDays(1);
        return await _uow.Appointments.FindAsync(a =>
            a.DoctorId == doctorId &&
            a.AppointmentDate >= dayStart &&
            a.AppointmentDate < dayEnd);
    }

    public async Task<IEnumerable<Appointment>> GetByPatientAsync(int patientId) =>
        await _uow.Appointments.FindAsync(a => a.PatientId == patientId);

    public async Task<Appointment> CreateAsync(Appointment appointment)
    {
        if (appointment.AppointmentDate < DateTime.Now)
            throw new BusinessException("Нельзя создать запись на прошедшее время.");

        var service = await _uow.MedicalServices.GetByIdAsync(appointment.MedicalServiceId)
            ?? throw new NotFoundException("MedicalService", appointment.MedicalServiceId);

        var startNew = appointment.AppointmentDate;
        var endNew = startNew.AddMinutes(service.DurationMinutes);

        // Проверка, что у врача нет пересечений по времени
        var doctorAppointments = (await _uow.Appointments.FindAsync(a =>
            a.DoctorId == appointment.DoctorId &&
            a.Status == AppointmentStatus.Scheduled &&
            a.AppointmentDate >= startNew.Date &&
            a.AppointmentDate < startNew.Date.AddDays(1))).ToList();

        foreach (var existing in doctorAppointments)
        {
            var existingService = await _uow.MedicalServices.GetByIdAsync(existing.MedicalServiceId);
            var existingEnd = existing.AppointmentDate.AddMinutes(existingService!.DurationMinutes);
            bool overlap = startNew < existingEnd && endNew > existing.AppointmentDate;
            if (overlap)
                throw new BusinessException(
                    $"У врача уже есть приём с {existing.AppointmentDate:HH:mm} до {existingEnd:HH:mm}.");
        }

        appointment.Status = AppointmentStatus.Scheduled;
        await _uow.Appointments.AddAsync(appointment);
        await _uow.SaveChangesAsync();
        return appointment;
    }

    public async Task ChangeStatusAsync(int appointmentId, AppointmentStatus newStatus)
    {
        var appointment = await _uow.Appointments.GetByIdAsync(appointmentId)
            ?? throw new NotFoundException("Appointment", appointmentId);
        appointment.Status = newStatus;
        _uow.Appointments.Update(appointment);
        await _uow.SaveChangesAsync();
    }

    public Task CancelAsync(int appointmentId) =>
        ChangeStatusAsync(appointmentId, AppointmentStatus.Cancelled);
}
