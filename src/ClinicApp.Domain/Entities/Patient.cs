using ClinicApp.Domain.Enums;

namespace ClinicApp.Domain.Entities;

/// <summary>
/// Пациент клиники — хранит персональные данные и ссылку на записи.
/// </summary>
public class Patient : BaseEntity
{
    public string LastName { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public DateTime BirthDate { get; set; }
    public Gender Gender { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string PolicyNumber { get; set; } = string.Empty;
    public string? Notes { get; set; }

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<Visit> Visits { get; set; } = new List<Visit>();

    public string FullName => $"{LastName} {FirstName} {MiddleName}".Trim();
}
