using InterviewEcommerce.Models;

namespace InterviewEcommerce.Repositories;

public interface ICustomerAccountRepository
{
    Task<CustomerAccountModel?> GetByEmailAsync(string email);
    Task<int> RegisterAsync(RegisterModel model, string passwordHash);
}
