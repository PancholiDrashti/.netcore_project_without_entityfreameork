using InterviewEcommerce.Models;

namespace InterviewEcommerce.Repositories;

public interface IAccountRepository
{
    Task<bool> HasUsersAsync();
    Task<AdminUserModel?> GetByEmailAsync(string email);
    Task<bool> CreateInitialAdminAsync(AdminUserModel user);
}
