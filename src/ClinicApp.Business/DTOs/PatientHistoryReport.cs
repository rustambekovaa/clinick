namespace ClinicApp.Business.DTOs;

/// <summary>
/// Данные для отчёта «История болезни пациента» — используется PdfReportService
/// для генерации PDF. Собирается в PatientHistoryReportBuilder одним проходом.
/// </summary>
public class PatientHistoryReport
{
    public string PatientFullName { get; set; } = "";
    public DateTime BirthDate { get; set; }
    public string Gender { get; set; } = "";
    public string Phone { get; set; } = "";
    public string PolicyNumber { get; set; } = "";
    public DateTime GeneratedAt { get; set; } = DateTime.Now;

    public List<VisitRecord> Visits { get; set; } = new();
}

public class VisitRecord
{
    public DateTime VisitDate { get; set; }
    public string DoctorName { get; set; } = "";
    public string Specialization { get; set; } = "";
    public string ServiceName { get; set; } = "";
    public string Complaints { get; set; } = "";
    public string Diagnosis { get; set; } = "";
    public string? Prescription { get; set; }
    public string? Recommendations { get; set; }
}
