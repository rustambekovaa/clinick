using ClinicApp.Domain.Entities;

namespace ClinicApp.Business.Services;

public interface IAuthService
{
    Task<User> LoginAsync(string login, string password);
    Task<User> RegisterAsync(User user, string plainPassword);
    Task ChangePasswordAsync(int userId, string oldPassword, string newPassword);
}
