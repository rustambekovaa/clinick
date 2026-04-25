using ClinicApp.Business.Exceptions;
using ClinicApp.Domain.Entities;
using ClinicApp.Domain.Interfaces;

namespace ClinicApp.Business.Services;

/// <summary>
/// Сервис авторизации. Хеширование паролей — BCrypt (без обратимости).
/// </summary>
public class AuthService : IAuthService
{
    private readonly IUnitOfWork _uow;

    public AuthService(IUnitOfWork uow) => _uow = uow;

    public async Task<User> LoginAsync(string login, string password)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            throw new AuthenticationException("Логин и пароль обязательны.");

        var users = await _uow.Users.FindAsync(u => u.Login == login && u.IsActive);
        var user = users.FirstOrDefault()
            ?? throw new AuthenticationException("Неверный логин или пароль.");

        if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            throw new AuthenticationException("Неверный логин или пароль.");

        return user;
    }

    public async Task<User> RegisterAsync(User user, string plainPassword)
    {
        if (string.IsNullOrWhiteSpace(plainPassword) || plainPassword.Length < 6)
            throw new BusinessException("Пароль должен содержать минимум 6 символов.");

        var exists = (await _uow.Users.FindAsync(u => u.Login == user.Login)).Any();
        if (exists) throw new BusinessException($"Пользователь с логином '{user.Login}' уже существует.");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(plainPassword);
        await _uow.Users.AddAsync(user);
        await _uow.SaveChangesAsync();
        return user;
    }

    public async Task ChangePasswordAsync(int userId, string oldPassword, string newPassword)
    {
        var user = await _uow.Users.GetByIdAsync(userId)
            ?? throw new NotFoundException("User", userId);

        if (!BCrypt.Net.BCrypt.Verify(oldPassword, user.PasswordHash))
            throw new AuthenticationException("Неверный старый пароль.");

        if (newPassword.Length < 6)
            throw new BusinessException("Новый пароль должен содержать минимум 6 символов.");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        _uow.Users.Update(user);
        await _uow.SaveChangesAsync();
    }
}
