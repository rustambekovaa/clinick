using ClinicApp.Domain.Enums;

namespace ClinicApp.Domain.Entities;

/// <summary>
/// Запись пациента на приём к врачу на конкретную услугу и время.
/// </summary>
public class Appointment : BaseEntity
{
    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    public int MedicalServiceId { get; set; }
    public MedicalService MedicalService { get; set; } = null!;

    public DateTime AppointmentDate { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Scheduled;
    public string? Notes { get; set; }

    // Связь 1:1 — если приём проведён, создаётся Visit
    public Visit? Visit { get; set; }
}
