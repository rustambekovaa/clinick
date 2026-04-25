namespace ClinicApp.Domain.Entities;

/// <summary>
/// Медицинская услуга (приём терапевта, УЗИ, анализ и т. д.) с ценой и длительностью.
/// </summary>
public class MedicalService : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int DurationMinutes { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
