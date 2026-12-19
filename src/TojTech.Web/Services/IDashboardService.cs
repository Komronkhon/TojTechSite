using TojTech.Web.ViewModels;

namespace TojTech.Web.Services;

/// <summary>Сводные показатели для главной страницы админ-панели.</summary>
public interface IDashboardService
{
    Task<DashboardViewModel> GetAsync();
}
