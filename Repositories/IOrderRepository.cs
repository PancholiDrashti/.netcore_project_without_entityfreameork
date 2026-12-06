using InterviewEcommerce.Models;

namespace InterviewEcommerce.Repositories;

public interface IOrderRepository
{
    Task<List<OrderModel>> GetAllAsync();
    Task<List<OrderModel>> GetByCustomerAsync(int customerId);
    Task PopulateChoicesAsync(OrderModel model);
    Task CreateAsync(OrderModel model);
    Task CreateCartOrderAsync(int customerId, IReadOnlyDictionary<int, int> cart);
}
