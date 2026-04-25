using ClinicApp.Domain.Entities;
using ClinicApp.Domain.Enums;

namespace ClinicApp.UI.Helpers;

/// <summary>
/// Сессия текущего пользователя + helper-методы для разграничения прав доступа.
/// Простой, но рабочий вариант RBAC без внешних библиотек.
/// </summary>
public static class UserSession
{
    public static User? CurrentUser { get; set; }

    public static UserRole? Role => CurrentUser?.Role;

    public static bool IsAdmin     => Role == UserRole.Administrator;
    public static bool IsDoctor    => Role == UserRole.Doctor;
    public static bool IsRegistrar => Role == UserRole.Registrar;

    /// <summary>Может управлять справочниками (врачи, услуги).</summary>
    public static bool CanManageCatalogs => IsAdmin;

    /// <summary>Может создавать/редактировать пациентов.</summary>
    public static bool CanManagePatients => IsAdmin || IsRegistrar;

    /// <summary>Может записывать пациентов на приём.</summary>
    public static bool CanBookAppointments => IsAdmin || IsRegistrar;

    /// <summary>Может оформлять визиты (диагноз, назначения).</summary>
    public static bool CanManageVisits => IsAdmin || IsDoctor;

    public static void Clear() => CurrentUser = null;
}
