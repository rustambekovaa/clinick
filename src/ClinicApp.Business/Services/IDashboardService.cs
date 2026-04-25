using ClinicApp.Business.DTOs;

namespace ClinicApp.Business.Services;

public interface IDashboardService
{
    Task<DashboardStats> GetStatsAsync();
}
