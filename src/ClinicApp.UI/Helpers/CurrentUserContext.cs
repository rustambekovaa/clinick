using ClinicApp.Domain.Enums;
using ClinicApp.Domain.Interfaces;

namespace ClinicApp.UI.Helpers;

/// <summary>
/// Реализация ICurrentUserContext для UI-слоя. Получает данные о текущем
/// пользователе из статического UserSession (он наполняется после успешного входа).
/// Зарегистрирован в DI-контейнере как Scoped, чтобы бизнес-сервисы могли
/// получать его через конструктор и не зависеть от UI напрямую.
/// </summary>
public sealed class CurrentUserContext : ICurrentUserContext
{
    public int? UserId => UserSession.CurrentUser?.Id;

    public string Login => UserSession.CurrentUser?.Login ?? string.Empty;

    public UserRole? Role => UserSession.CurrentUser?.Role;

    public bool IsAuthenticated => UserSession.CurrentUser != null;
}
