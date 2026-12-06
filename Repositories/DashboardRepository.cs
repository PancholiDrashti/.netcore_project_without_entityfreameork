using InterviewEcommerce.Data;
using InterviewEcommerce.Models;
using MySqlConnector;

namespace InterviewEcommerce.Repositories;

public sealed class DashboardRepository : IDashboardRepository
{
    private readonly DBConnection _db;

    public DashboardRepository(DBConnection db)
    {
        _db = db;
    }

    public async Task<DashboardModel> GetSummaryAsync()
    {
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();

        return new DashboardModel
        {
            CategoryCount = await GetCountAsync(connection, "categories"),
            ProductCount = await GetCountAsync(connection, "products"),
            CustomerCount = await GetCountAsync(connection, "customers"),
            OrderCount = await GetCountAsync(connection, "orders")
        };
    }

    private static async Task<int> GetCountAsync(MySqlConnection connection, string table)
    {
        using var command = new MySqlCommand($"SELECT COUNT(*) FROM {table}", connection);
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }
}
