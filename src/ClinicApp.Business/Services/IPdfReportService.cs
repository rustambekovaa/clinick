namespace ClinicApp.Business.Services;

public interface IPdfReportService
{
    /// <summary>
    /// Генерирует PDF «История болезни пациента» и сохраняет по указанному пути.
    /// </summary>
    Task GeneratePatientHistoryAsync(int patientId, string outputPath);
}
