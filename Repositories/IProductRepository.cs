using InterviewEcommerce.Models;

namespace InterviewEcommerce.Repositories;

public interface IProductRepository
{
    Task<List<CategoryModel>> GetCategoriesAsync();
    Task<List<ProductModel>> GetAllAsync(string search = "");
    Task<List<ProductModel>> GetStoreProductsAsync(string search = "", int? categoryId = null);
    Task<ProductModel?> GetStoreProductAsync(int id);
    Task<List<ProductModel>> GetStoreProductsByIdsAsync(IEnumerable<int> ids);
    Task<int> InsertAsync(ProductModel model);
    Task<ProductModel?> GetByIdAsync(int id);
    Task<int> UpdateAsync(ProductModel model);
    Task<int> DeleteAsync(int id);
}
