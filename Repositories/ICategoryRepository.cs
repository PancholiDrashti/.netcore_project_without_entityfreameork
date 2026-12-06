using InterviewEcommerce.Models;

namespace InterviewEcommerce.Repositories;

public interface ICategoryRepository
{
    Task<List<CategoryModel>> GetAllAsync();
    Task<CategoryModel?> GetByIdAsync(int id);
    Task<int> InsertAsync(CategoryModel model);
    Task<int> UpdateAsync(CategoryModel model);
    Task<int> DeleteAsync(int id);
}
