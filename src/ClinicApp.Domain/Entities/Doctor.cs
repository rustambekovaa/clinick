namespace ClinicApp.Domain.Entities;

/// <summary>
/// Профиль врача. Каждый врач привязан к учётной записи (User).
/// </summary>
public class Doctor : BaseEntity
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public string LastName { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string Specialization { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Cabinet { get; set; }
    public int ExperienceYears { get; set; }

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<Visit> Visits { get; set; } = new List<Visit>();

    public string FullName => $"{LastName} {FirstName} {MiddleName}".Trim();
}
