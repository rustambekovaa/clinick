using ClinicApp.Domain.Entities;

namespace ClinicApp.Domain.Interfaces;

/// <summary>
/// Паттерн Unit of Work — группирует работу нескольких репозиториев в одну транзакцию.
/// </summary>
public interface IUnitOfWork : IDisposable
{
    IRepository<User> Users { get; }
    IRepository<Patient> Patients { get; }
    IRepository<Doctor> Doctors { get; }
    IRepository<MedicalService> MedicalServices { get; }
    IRepository<Appointment> Appointments { get; }
    IRepository<Visit> Visits { get; }

    Task<int> SaveChangesAsync();
}
