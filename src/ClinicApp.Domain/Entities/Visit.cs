namespace ClinicApp.Domain.Entities;

/// <summary>
/// Фактическое посещение — запись врача по итогам приёма (диагноз, назначения).
/// Формирует историю болезни пациента.
/// </summary>
public class Visit : BaseEntity
{
    public int AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    public DateTime VisitDate { get; set; }
    public string Complaints { get; set; } = string.Empty;
    public string Diagnosis { get; set; } = string.Empty;
    public string? Prescription { get; set; }
    public string? Recommendations { get; set; }
}
