using InterviewEcommerce.Models;

namespace InterviewEcommerce.Repositories;

public interface ICustomerRepository
{
    Task<List<CustomerModel>> GetAllAsync(string search = "");
    Task<CustomerModel?> GetByIdAsync(int id);
    Task<int> InsertAsync(CustomerModel customer);
    Task<int> UpdateAsync(CustomerModel customer);
    Task<int> DeleteAsync(int id);
}
