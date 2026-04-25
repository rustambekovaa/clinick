using ClinicApp.Data.Repositories;
using ClinicApp.Domain.Entities;
using ClinicApp.Domain.Interfaces;

namespace ClinicApp.Data;

/// <summary>
/// Реализация Unit of Work. Единственный экземпляр DbContext на транзакцию,
/// все репозитории работают с ним согласованно. Коммит — через SaveChangesAsync.
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly ClinicDbContext _context;
    private bool _disposed;

    public IRepository<User> Users { get; }
    public IRepository<Patient> Patients { get; }
    public IRepository<Doctor> Doctors { get; }
    public IRepository<MedicalService> MedicalServices { get; }
    public IRepository<Appointment> Appointments { get; }
    public IRepository<Visit> Visits { get; }

    public UnitOfWork(ClinicDbContext context)
    {
        _context = context;
        Users = new Repository<User>(context);
        Patients = new Repository<Patient>(context);
        Doctors = new Repository<Doctor>(context);
        MedicalServices = new Repository<MedicalService>(context);
        Appointments = new Repository<Appointment>(context);
        Visits = new Repository<Visit>(context);
    }

    public async Task<int> SaveChangesAsync() => await _context.SaveChangesAsync();

    public void Dispose()
    {
        if (_disposed) return;
        _context.Dispose();
        _disposed = true;
        GC.SuppressFinalize(this);
    }
}
