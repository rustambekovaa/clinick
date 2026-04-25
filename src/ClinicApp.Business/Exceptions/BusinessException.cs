namespace ClinicApp.Business.Exceptions;

/// <summary>
/// Ошибки бизнес-логики, понятные пользователю.
/// UI-слой перехватывает их и показывает сообщение без технических деталей.
/// </summary>
public class BusinessException : Exception
{
    public BusinessException(string message) : base(message) { }
}

public class NotFoundException : BusinessException
{
    public NotFoundException(string entity, int id)
        : base($"Запись '{entity}' с идентификатором {id} не найдена.") { }
}

public class AuthenticationException : BusinessException
{
    public AuthenticationException(string message) : base(message) { }
}
