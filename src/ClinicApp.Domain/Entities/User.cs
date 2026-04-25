using ClinicApp.Domain.Enums;

namespace ClinicApp.Domain.Entities;

/// <summary>
/// Учётная запись пользователя системы.
/// Одна учётная запись может быть привязана к одному врачу (если Role = Doctor).
/// </summary>
public class User : BaseEntity
{
    public string Login { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;

    // Навигационное свойство: профиль врача, если роль — врач
    public Doctor? Doctor { get; set; }
}
