using InterviewEcommerce.Data;
using InterviewEcommerce.Models;
using MySqlConnector;

namespace InterviewEcommerce.Repositories;

public sealed class CategoryRepository : ICategoryRepository
{
    private readonly DBConnection _db;

    public CategoryRepository(DBConnection db)
    {
        _db = db;
    }

    public async Task<List<CategoryModel>> GetAllAsync()
    {
        var list = new List<CategoryModel>();
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();

        using var command = new MySqlCommand(
            "SELECT * FROM categories ORDER BY id DESC",
            connection);
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            list.Add(ReadCategory(reader));
        }

        return list;
    }

    public async Task<CategoryModel?> GetByIdAsync(int id)
    {
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();

        using var command = new MySqlCommand(
            "SELECT * FROM categories WHERE id=@id",
            connection);
        command.Parameters.AddWithValue("@id", id);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadCategory(reader) : null;
    }

    public async Task<int> InsertAsync(CategoryModel model)
    {
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();

        using var command = new MySqlCommand(
            @"INSERT INTO categories (category_name, description, status)
              VALUES (@name, @description, @status)",
            connection);
        AddParameters(command, model);
        return await command.ExecuteNonQueryAsync();
    }

    public async Task<int> UpdateAsync(CategoryModel model)
    {
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();

        using var command = new MySqlCommand(
            @"UPDATE categories SET category_name=@name, description=@description, status=@status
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
            @"DELETE FROM categories
              WHERE id=@id
              AND NOT EXISTS (SELECT 1 FROM products WHERE category_id=@id)",
            connection);
        command.Parameters.AddWithValue("@id", id);
        return await command.ExecuteNonQueryAsync();
    }

    private static CategoryModel ReadCategory(MySqlDataReader reader)
    {
        return new CategoryModel
        {
            Id = Convert.ToInt32(reader["id"]),
            CategoryName = reader["category_name"].ToString()!,
            Description = reader["description"] == DBNull.Value ? null : reader["description"].ToString(),
            Status = Convert.ToBoolean(reader["status"])
        };
    }

    private static void AddParameters(MySqlCommand command, CategoryModel model)
    {
        command.Parameters.AddWithValue("@name", model.CategoryName);
        command.Parameters.AddWithValue("@description", (object?)model.Description ?? DBNull.Value);
        command.Parameters.AddWithValue("@status", model.Status);
    }
}
