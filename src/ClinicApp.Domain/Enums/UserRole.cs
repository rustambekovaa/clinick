namespace ClinicApp.Domain.Enums;

/// <summary>
/// Роль пользователя в системе. Используется для разграничения прав доступа.
/// </summary>
public enum UserRole
{
    Administrator = 1,
    Doctor = 2,
    Registrar = 3
}
