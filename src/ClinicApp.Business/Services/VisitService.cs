using ClinicApp.Business.Exceptions;
using ClinicApp.Domain.Entities;
using ClinicApp.Domain.Enums;
using ClinicApp.Domain.Interfaces;

namespace ClinicApp.Business.Services;

/// <summary>
/// Бизнес-логика истории посещений.
/// Визит создаётся на основе записи на приём (Appointment) — так мы сохраняем
/// связь между "плановой записью" и "фактом посещения" в истории болезни.
/// </summary>
public class VisitService : IVisitService
{
    private readonly IUnitOfWork _uow;

    public VisitService(IUnitOfWork uow) => _uow = uow;

    public async Task<IEnumerable<Visit>> GetAllAsync() => await _uow.Visits.GetAllAsync();

    public async Task<IEnumerable<Visit>> GetByPatientAsync(int patientId) =>
        await _uow.Visits.FindAsync(v => v.PatientId == patientId);

    public async Task<IEnumerable<Visit>> GetByDoctorAsync(int doctorId) =>
        await _uow.Visits.FindAsync(v => v.DoctorId == doctorId);

    public async Task<Visit> GetByIdAsync(int id) =>
        await _uow.Visits.GetByIdAsync(id) ?? throw new NotFoundException("Visit", id);

    public async Task<Visit> CreateFromAppointmentAsync(int appointmentId, string complaints,
        string diagnosis, string? prescription, string? recommendations)
    {
        if (string.IsNullOrWhiteSpace(complaints))
            throw new BusinessException("Укажите жалобы пациента.");
        if (string.IsNullOrWhiteSpace(diagnosis))
            throw new BusinessException("Диагноз обязателен.");

        var appointment = await _uow.Appointments.GetByIdAsync(appointmentId)
            ?? throw new NotFoundException("Appointment", appointmentId);

        // не даём создать повторно визит по той же записи
        var existing = (await _uow.Visits.FindAsync(v => v.AppointmentId == appointmentId)).FirstOrDefault();
        if (existing != null)
            throw new BusinessException("Для этой записи уже создан визит.");

        if (appointment.Status == AppointmentStatus.Cancelled)
            throw new BusinessException("Нельзя оформить визит по отменённой записи.");

        var visit = new Visit
        {
            AppointmentId = appointment.Id,
            PatientId = appointment.PatientId,
            DoctorId = appointment.DoctorId,
            VisitDate = DateTime.Now,
            Complaints = complaints.Trim(),
            Diagnosis = diagnosis.Trim(),
            Prescription = string.IsNullOrWhiteSpace(prescription) ? null : prescription!.Trim(),
            Recommendations = string.IsNullOrWhiteSpace(recommendations) ? null : recommendations!.Trim()
        };

        await _uow.Visits.AddAsync(visit);

        appointment.Status = AppointmentStatus.Completed;
        _uow.Appointments.Update(appointment);

        await _uow.SaveChangesAsync();
        return visit;
    }

    public async Task UpdateAsync(Visit visit)
    {
        if (string.IsNullOrWhiteSpace(visit.Diagnosis))
            throw new BusinessException("Диагноз обязателен.");

        var exists = (await _uow.Visits.FindAsync(v => v.Id == visit.Id)).Any();
        if (!exists) throw new NotFoundException("Visit", visit.Id);

        _uow.Visits.Update(visit);
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var visit = await _uow.Visits.GetByIdAsync(id)
            ?? throw new NotFoundException("Visit", id);
        _uow.Visits.Remove(visit);
        await _uow.SaveChangesAsync();
    }
}
