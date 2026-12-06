using InterviewEcommerce.Data;
using InterviewEcommerce.Models;
using MySqlConnector;

namespace InterviewEcommerce.Repositories;

public sealed class ProductRepository : IProductRepository
{
    private readonly DBConnection _db;

    public ProductRepository(DBConnection db)
    {
        _db = db;
    }

    public async Task<List<CategoryModel>> GetCategoriesAsync()
    {
        var list = new List<CategoryModel>();
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();

        using var command = new MySqlCommand(
            "SELECT id, category_name FROM categories WHERE status=1",
            connection);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new CategoryModel
            {
                Id = Convert.ToInt32(reader["id"]),
                CategoryName = reader["category_name"].ToString()!
            });
        }

        return list;
    }

    public async Task<List<ProductModel>> GetAllAsync(string search = "")
    {
        var list = new List<ProductModel>();
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();

        const string query = """
            SELECT p.*, c.category_name
            FROM products p
            INNER JOIN categories c ON p.category_id=c.id
            WHERE p.product_name LIKE @search
            ORDER BY p.id DESC
            """;

        using var command = new MySqlCommand(query, connection);
        command.Parameters.AddWithValue("@search", "%" + search + "%");
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(ReadAdminProduct(reader));
        }

        return list;
    }

    public async Task<List<ProductModel>> GetStoreProductsAsync(string search = "", int? categoryId = null)
    {
        var products = new List<ProductModel>();
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();

        var categoryFilter = categoryId.HasValue ? "AND p.category_id = @categoryId" : "";
        var query = $"""
            SELECT p.id, p.category_id, p.product_name, p.price, p.quantity,
                   p.description, p.status, c.category_name
            FROM products p
            INNER JOIN categories c ON c.id = p.category_id
            WHERE p.status = 1 AND p.quantity > 0
              AND (p.product_name LIKE @search OR c.category_name LIKE @search)
              {categoryFilter}
            ORDER BY p.id DESC
            """;

        using var command = new MySqlCommand(query, connection);
        command.Parameters.AddWithValue("@search", $"%{search}%");
        if (categoryId.HasValue)
        {
            command.Parameters.AddWithValue("@categoryId", categoryId.Value);
        }
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            products.Add(ReadStoreProduct(reader));
        }

        return products;
    }

    public async Task<ProductModel?> GetStoreProductAsync(int id)
    {
        var products = await GetStoreProductsByIdsAsync(new[] { id });
        return products.FirstOrDefault();
    }

    public async Task<List<ProductModel>> GetStoreProductsByIdsAsync(IEnumerable<int> ids)
    {
        var productIds = ids.Distinct().ToArray();
        if (productIds.Length == 0)
        {
            return new List<ProductModel>();
        }

        await using var connection = _db.GetConnection();
        await connection.OpenAsync();

        var parameterNames = productIds.Select((_, index) => $"@id{index}").ToArray();
        var query = $"""
            SELECT p.id, p.category_id, p.product_name, p.price, p.quantity,
                   p.description, p.status, c.category_name
            FROM products p
            INNER JOIN categories c ON c.id = p.category_id
            WHERE p.id IN ({string.Join(", ", parameterNames)})
            """;

        using var command = new MySqlCommand(query, connection);
        for (var index = 0; index < productIds.Length; index++)
        {
            command.Parameters.AddWithValue(parameterNames[index], productIds[index]);
        }

        var products = new List<ProductModel>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            products.Add(ReadStoreProduct(reader));
        }

        return products;
    }

    public async Task<int> InsertAsync(ProductModel model)
    {
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();

        using var command = new MySqlCommand(
            @"INSERT INTO products
              (category_id, product_name, price, quantity, description, status)
              VALUES (@category, @name, @price, @quantity, @description, @status)",
            connection);
        AddParameters(command, model);
        return await command.ExecuteNonQueryAsync();
    }

    public async Task<ProductModel?> GetByIdAsync(int id)
    {
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();

        using var command = new MySqlCommand(
            "SELECT * FROM products WHERE id=@id",
            connection);
        command.Parameters.AddWithValue("@id", id);

        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new ProductModel
        {
            Id = Convert.ToInt32(reader["id"]),
            CategoryId = Convert.ToInt32(reader["category_id"]),
            ProductName = reader["product_name"].ToString()!,
            Price = Convert.ToDecimal(reader["price"]),
            Quantity = Convert.ToInt32(reader["quantity"]),
            Description = reader["description"] == DBNull.Value ? null : reader["description"].ToString(),
            Status = Convert.ToBoolean(reader["status"])
        };
    }

    public async Task<int> UpdateAsync(ProductModel model)
    {
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();

        using var command = new MySqlCommand(
            @"UPDATE products SET
              category_id=@category, product_name=@name, price=@price,
              quantity=@quantity, description=@description, status=@status
              WHERE id=@id",
            connection);
        AddParameters(command, model);
        command.Parameters.AddWithValue("@id", model.Id);
        return await command.ExecuteNonQueryAsync();
    }

    public async Task<int> DeleteAsync(int id)
    {
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();

        using var command = new MySqlCommand(
            @"DELETE FROM products
              WHERE id=@id
              AND NOT EXISTS (SELECT 1 FROM order_details WHERE product_id=@id)",
            connection);
        command.Parameters.AddWithValue("@id", id);
        return await command.ExecuteNonQueryAsync();
    }

    private static ProductModel ReadAdminProduct(MySqlDataReader reader)
    {
        return new ProductModel
        {
            Id = Convert.ToInt32(reader["id"]),
            CategoryId = Convert.ToInt32(reader["category_id"]),
            ProductName = reader["product_name"].ToString()!,
            CategoryName = reader["category_name"].ToString(),
            Price = Convert.ToDecimal(reader["price"]),
            Quantity = Convert.ToInt32(reader["quantity"]),
            Description = reader["description"] == DBNull.Value ? null : reader["description"].ToString(),
            Status = Convert.ToBoolean(reader["status"])
        };
    }

    private static ProductModel ReadStoreProduct(MySqlDataReader reader)
    {
        return new ProductModel
        {
            Id = Convert.ToInt32(reader["id"]),
            CategoryId = Convert.ToInt32(reader["category_id"]),
            ProductName = reader["product_name"].ToString()!,
            CategoryName = reader["category_name"].ToString(),
            Price = Convert.ToDecimal(reader["price"]),
            Quantity = Convert.ToInt32(reader["quantity"]),
            Description = reader["description"] == DBNull.Value ? null : reader["description"].ToString(),
            Status = Convert.ToBoolean(reader["status"])
        };
    }

    private static void AddParameters(MySqlCommand command, ProductModel model)
    {
        command.Parameters.AddWithValue("@category", model.CategoryId);
        command.Parameters.AddWithValue("@name", model.ProductName);
        command.Parameters.AddWithValue("@price", model.Price);
        command.Parameters.AddWithValue("@quantity", model.Quantity);
        command.Parameters.AddWithValue("@description", (object?)model.Description ?? DBNull.Value);
        command.Parameters.AddWithValue("@status", model.Status);
    }
}
