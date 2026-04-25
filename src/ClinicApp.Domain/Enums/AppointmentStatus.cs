namespace ClinicApp.Domain.Enums;

/// <summary>
/// Статус записи пациента на приём.
/// </summary>
public enum AppointmentStatus
{
    Scheduled = 1,   // Запланирован
    Completed = 2,   // Проведён
    Cancelled = 3,   // Отменён
    NoShow = 4       // Пациент не пришёл
}
