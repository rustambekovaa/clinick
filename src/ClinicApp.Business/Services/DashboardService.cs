using ClinicApp.Business.DTOs;
using ClinicApp.Domain.Enums;
using ClinicApp.Domain.Interfaces;

namespace ClinicApp.Business.Services;

/// <summary>
/// Собирает агрегированные показатели по клинике — используется на дашборде.
/// Вся логика — LINQ поверх репозиториев: количество, суммы, группировки.
/// </summary>
public class DashboardService : IDashboardService
{
    private readonly IUnitOfWork _uow;

    public DashboardService(IUnitOfWork uow) => _uow = uow;

    public async Task<DashboardStats> GetStatsAsync()
    {
        // Подтягиваем справочники один раз — дальше работаем в памяти
        var patients     = (await _uow.Patients.GetAllAsync()).ToList();
        var doctors      = (await _uow.Doctors.GetAllAsync()).ToList();
        var services     = (await _uow.MedicalServices.GetAllAsync()).ToList();
        var appointments = (await _uow.Appointments.GetAllAsync()).ToList();
        var visits       = (await _uow.Visits.GetAllAsync()).ToList();

        var today     = DateTime.Today;
        var weekStart = today.AddDays(-(int)today.DayOfWeek + (today.DayOfWeek == DayOfWeek.Sunday ? -6 : 1));
        var weekEnd   = weekStart.AddDays(7);
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var monthEnd   = monthStart.AddMonths(1);

        var stats = new DashboardStats
        {
            TotalPatients = patients.Count,
            TotalDoctors  = doctors.Count,
            TotalServices = services.Count(s => s.IsActive),

            AppointmentsToday = appointments.Count(a =>
                a.AppointmentDate.Date == today),

            AppointmentsThisWeek = appointments.Count(a =>
                a.AppointmentDate >= weekStart && a.AppointmentDate < weekEnd),

            ScheduledCount = appointments.Count(a =>
                a.Status == AppointmentStatus.Scheduled &&
                a.AppointmentDate >= DateTime.Now),

            VisitsThisMonth = visits.Count(v =>
                v.VisitDate >= monthStart && v.VisitDate < monthEnd),

            // Выручка = сумма цен услуг по визитам этого месяца
            RevenueThisMonth = visits
                .Where(v => v.VisitDate >= monthStart && v.VisitDate < monthEnd)
                .Join(appointments, v => v.AppointmentId, a => a.Id, (v, a) => a)
                .Join(services, a => a.MedicalServiceId, s => s.Id, (a, s) => s.Price)
                .Sum(),

            // Топ-5 врачей по числу записей за месяц
            TopDoctors = appointments
                .Where(a => a.AppointmentDate >= monthStart && a.AppointmentDate < monthEnd)
                .GroupBy(a => a.DoctorId)
                .Select(g =>
                {
                    var d = doctors.FirstOrDefault(x => x.Id == g.Key);
                    return new DoctorWorkload
                    {
                        DoctorName = d?.FullName ?? "—",
                        Specialization = d?.Specialization ?? "",
                        AppointmentCount = g.Count()
                    };
                })
                .OrderByDescending(x => x.AppointmentCount)
                .Take(5)
                .ToList(),

            // Расписание на сегодня
            TodayList = appointments
                .Where(a => a.AppointmentDate.Date == today)
                .OrderBy(a => a.AppointmentDate)
                .Take(10)
                .Select(a => new TodayAppointment
                {
                    Time = a.AppointmentDate,
                    PatientName = patients.FirstOrDefault(p => p.Id == a.PatientId)?.FullName ?? "—",
                    DoctorName  = doctors.FirstOrDefault(d => d.Id == a.DoctorId)?.FullName ?? "—",
                    ServiceName = services.FirstOrDefault(s => s.Id == a.MedicalServiceId)?.Name ?? "—",
                    StatusText  = StatusToString(a.Status)
                })
                .ToList()
        };

        return stats;
    }

    private static string StatusToString(AppointmentStatus s) => s switch
    {
        AppointmentStatus.Scheduled => "Запланирован",
        AppointmentStatus.Completed => "Проведён",
        AppointmentStatus.Cancelled => "Отменён",
        AppointmentStatus.NoShow    => "Не пришёл",
        _ => s.ToString()
    };
}
