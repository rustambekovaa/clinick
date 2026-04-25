using ClinicApp.Business.Exceptions;
using ClinicApp.Domain.Entities;
using ClinicApp.Domain.Interfaces;

namespace ClinicApp.Business.Services;

public class PatientService : IPatientService
{
    private readonly IUnitOfWork _uow;

    public PatientService(IUnitOfWork uow) => _uow = uow;

    public async Task<IEnumerable<Patient>> GetAllAsync() => await _uow.Patients.GetAllAsync();

    public async Task<Patient> GetByIdAsync(int id) =>
        await _uow.Patients.GetByIdAsync(id) ?? throw new NotFoundException("Patient", id);

    public async Task<IEnumerable<Patient>> SearchAsync(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return await GetAllAsync();
        var q = query.Trim().ToLower();
        return await _uow.Patients.FindAsync(p =>
            p.LastName.ToLower().Contains(q) ||
            p.FirstName.ToLower().Contains(q) ||
            p.Phone.Contains(q) ||
            p.PolicyNumber.Contains(q));
    }

    public async Task<Patient> CreateAsync(Patient patient)
    {
        Validate(patient);
        var duplicates = await _uow.Patients.FindAsync(p => p.PolicyNumber == patient.PolicyNumber);
        if (duplicates.Any())
            throw new BusinessException($"Пациент с полисом {patient.PolicyNumber} уже зарегистрирован.");

        await _uow.Patients.AddAsync(patient);
        await _uow.SaveChangesAsync();
        return patient;
    }

    public async Task UpdateAsync(Patient patient)
    {
        Validate(patient);
        _ = await _uow.Patients.GetByIdAsync(patient.Id)
            ?? throw new NotFoundException("Patient", patient.Id);
        _uow.Patients.Update(patient);
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var patient = await _uow.Patients.GetByIdAsync(id)
            ?? throw new NotFoundException("Patient", id);
        _uow.Patients.Remove(patient);
        await _uow.SaveChangesAsync();
    }

    private static void Validate(Patient p)
    {
        if (string.IsNullOrWhiteSpace(p.LastName)) throw new BusinessException("Фамилия обязательна.");
        if (string.IsNullOrWhiteSpace(p.FirstName)) throw new BusinessException("Имя обязательно.");
        if (string.IsNullOrWhiteSpace(p.Phone)) throw new BusinessException("Телефон обязателен.");
        if (string.IsNullOrWhiteSpace(p.PolicyNumber)) throw new BusinessException("Номер полиса обязателен.");
        if (p.BirthDate > DateTime.Today) throw new BusinessException("Дата рождения не может быть в будущем.");
        if (p.BirthDate < new DateTime(1900, 1, 1)) throw new BusinessException("Некорректная дата рождения.");
    }
}
