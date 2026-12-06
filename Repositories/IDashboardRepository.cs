using InterviewEcommerce.Models;

namespace InterviewEcommerce.Repositories;

public interface IDashboardRepository
{
    Task<DashboardModel> GetSummaryAsync();
}
