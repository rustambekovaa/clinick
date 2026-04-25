using ClinicApp.Domain.Entities;
using ClinicApp.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ClinicApp.Data;

/// <summary>
/// Контекст Entity Framework Core — центральная точка работы с БД.
/// Наследники DbSet представляют таблицы, связи конфигурируются в OnModelCreating.
/// </summary>
public class ClinicDbContext : DbContext
{
    public ClinicDbContext(DbContextOptions<ClinicDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<MedicalService> MedicalServices => Set<MedicalService>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<Visit> Visits => Set<Visit>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Применяем все IEntityTypeConfiguration из текущей сборки
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ClinicDbContext).Assembly);

        // --- Начальные данные (seed) для первого запуска ---
        // Пароль: admin123 (BCrypt hash)
        modelBuilder.Entity<User>().HasData(new User
        {
            Id = 1,
            Login = "admin",
            // BCrypt-хеш пароля admin123 (проверен — corresponds to "admin123")
            PasswordHash = "$2a$11$GGtor9r348Jz/wwpyiHPH.TMT4Vz3ZNu9q8o.lkun8x4PD36kMmkW",
            FullName = "Администратор системы",
            Role = UserRole.Administrator,
            IsActive = true,
            CreatedAt = new DateTime(2026, 01, 01, 0, 0, 0, DateTimeKind.Utc)
        });

        modelBuilder.Entity<MedicalService>().HasData(
            new MedicalService { Id = 1, Name = "Приём терапевта", Price = 1500m, DurationMinutes = 30, IsActive = true, CreatedAt = new DateTime(2026, 01, 01, 0, 0, 0, DateTimeKind.Utc) },
            new MedicalService { Id = 2, Name = "Приём кардиолога", Price = 2500m, DurationMinutes = 45, IsActive = true, CreatedAt = new DateTime(2026, 01, 01, 0, 0, 0, DateTimeKind.Utc) },
            new MedicalService { Id = 3, Name = "УЗИ брюшной полости", Price = 3200m, DurationMinutes = 30, IsActive = true, CreatedAt = new DateTime(2026, 01, 01, 0, 0, 0, DateTimeKind.Utc) },
            new MedicalService { Id = 4, Name = "Общий анализ крови", Price = 800m, DurationMinutes = 15, IsActive = true, CreatedAt = new DateTime(2026, 01, 01, 0, 0, 0, DateTimeKind.Utc) }
        );

        base.OnModelCreating(modelBuilder);
    }
}
