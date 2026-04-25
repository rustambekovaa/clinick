namespace ClinicApp.Business.DTOs;

/// <summary>
/// Агрегированная статистика клиники для главного экрана.
/// Собирается DashboardService одним запросом — каждая цифра = LINQ-агрегация.
/// </summary>
public class DashboardStats
{
    public int TotalPatients { get; set; }
    public int TotalDoctors { get; set; }
    public int TotalServices { get; set; }

    public int AppointmentsToday { get; set; }
    public int AppointmentsThisWeek { get; set; }
    public int ScheduledCount { get; set; }

    public int VisitsThisMonth { get; set; }
    public decimal RevenueThisMonth { get; set; }

    public List<DoctorWorkload> TopDoctors { get; set; } = new();
    public List<TodayAppointment> TodayList { get; set; } = new();
}

public class DoctorWorkload
{
    public string DoctorName { get; set; } = "";
    public string Specialization { get; set; } = "";
    public int AppointmentCount { get; set; }
}

public class TodayAppointment
{
    public DateTime Time { get; set; }
    public string PatientName { get; set; } = "";
    public string DoctorName { get; set; } = "";
    public string ServiceName { get; set; } = "";
    public string StatusText { get; set; } = "";
}
