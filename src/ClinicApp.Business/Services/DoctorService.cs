using ClinicApp.Business.Exceptions;
using ClinicApp.Domain.Entities;
using ClinicApp.Domain.Enums;
using ClinicApp.Domain.Interfaces;

namespace ClinicApp.Business.Services;

public class DoctorService : IDoctorService
{
    private readonly IUnitOfWork _uow;

    public DoctorService(IUnitOfWork uow) => _uow = uow;

    public async Task<IEnumerable<Doctor>> GetAllAsync() => await _uow.Doctors.GetAllAsync();

    public async Task<Doctor> GetByIdAsync(int id) =>
        await _uow.Doctors.GetByIdAsync(id) ?? throw new NotFoundException("Doctor", id);

    public async Task<Doctor?> GetByUserIdAsync(int userId) =>
        (await _uow.Doctors.FindAsync(d => d.UserId == userId)).FirstOrDefault();

    public async Task<Doctor> CreateAsync(Doctor doctor, string login, string password)
    {
        if (string.IsNullOrWhiteSpace(doctor.LastName) || string.IsNullOrWhiteSpace(doctor.FirstName))
            throw new BusinessException("ФИО врача обязательно.");
        if (string.IsNullOrWhiteSpace(doctor.Specialization))
            throw new BusinessException("Специализация обязательна.");

        var existing = (await _uow.Users.FindAsync(u => u.Login == login)).Any();
        if (existing) throw new BusinessException("Пользователь с таким логином уже существует.");

        var user = new User
        {
            Login = login,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            FullName = doctor.FullName,
            Role = UserRole.Doctor,
            IsActive = true
        };

        await _uow.Users.AddAsync(user);
        await _uow.SaveChangesAsync();

        doctor.UserId = user.Id;
        await _uow.Doctors.AddAsync(doctor);
        await _uow.SaveChangesAsync();

        return doctor;
    }

    public async Task UpdateAsync(Doctor doctor)
    {
        _ = await _uow.Doctors.GetByIdAsync(doctor.Id)
            ?? throw new NotFoundException("Doctor", doctor.Id);
        _uow.Doctors.Update(doctor);
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var doctor = await _uow.Doctors.GetByIdAsync(id)
            ?? throw new NotFoundException("Doctor", id);
        _uow.Doctors.Remove(doctor);
        await _uow.SaveChangesAsync();
    }
}
