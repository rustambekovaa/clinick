using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ClinicApp.Data;

/// <summary>
/// Фабрика DbContext для дизайн-времени.
/// EF Core Tools (dotnet ef migrations/update) ищет этот класс автоматически,
/// когда не может создать контекст через DI-контейнер приложения.
///
/// Используется только для миграций. Во время обычного запуска приложения
/// DbContext создаётся через Dependency Injection в App.axaml.cs.
/// </summary>
public class ClinicDbContextFactory : IDesignTimeDbContextFactory<ClinicDbContext>
{
    // Строка подключения совпадает с docker-compose.yml + appsettings.json
    private const string ConnectionString =
        "Server=localhost,1433;Database=ClinicDb;User Id=sa;Password=YourStrong!Pass123;TrustServerCertificate=True;Encrypt=False;";

    public ClinicDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ClinicDbContext>();
        optionsBuilder.UseSqlServer(ConnectionString);
        return new ClinicDbContext(optionsBuilder.Options);
    }
}
