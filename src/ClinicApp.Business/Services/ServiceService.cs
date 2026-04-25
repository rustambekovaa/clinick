using ClinicApp.Business.Exceptions;
using ClinicApp.Domain.Entities;
using ClinicApp.Domain.Interfaces;

namespace ClinicApp.Business.Services;

/// <summary>
/// Бизнес-логика каталога медицинских услуг (приём терапевта, УЗИ и т.п.).
/// </summary>
public class ServiceService : IServiceService
{
    private readonly IUnitOfWork _uow;

    public ServiceService(IUnitOfWork uow) => _uow = uow;

    public async Task<IEnumerable<MedicalService>> GetAllAsync() =>
        await _uow.MedicalServices.GetAllAsync();

    public async Task<IEnumerable<MedicalService>> GetActiveAsync() =>
        await _uow.MedicalServices.FindAsync(s => s.IsActive);

    public async Task<MedicalService> GetByIdAsync(int id) =>
        await _uow.MedicalServices.GetByIdAsync(id)
            ?? throw new NotFoundException("MedicalService", id);

    public async Task<MedicalService> CreateAsync(MedicalService service)
    {
        Validate(service);
        await _uow.MedicalServices.AddAsync(service);
        await _uow.SaveChangesAsync();
        return service;
    }

    public async Task UpdateAsync(MedicalService service)
    {
        Validate(service);
        // Проверяем существование через FindAsync(predicate) — он AsNoTracking,
        // поэтому не ломает трекер при последующем Update.
        var exists = (await _uow.MedicalServices.FindAsync(s => s.Id == service.Id)).Any();
        if (!exists) throw new NotFoundException("MedicalService", service.Id);

        _uow.MedicalServices.Update(service);
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var service = await _uow.MedicalServices.GetByIdAsync(id)
            ?? throw new NotFoundException("MedicalService", id);
        _uow.MedicalServices.Remove(service);
        await _uow.SaveChangesAsync();
    }

    private static void Validate(MedicalService s)
    {
        if (string.IsNullOrWhiteSpace(s.Name))
            throw new BusinessException("Название услуги обязательно.");
        if (s.Price < 0)
            throw new BusinessException("Цена не может быть отрицательной.");
        if (s.DurationMinutes <= 0)
            throw new BusinessException("Длительность должна быть больше нуля минут.");
    }
}
