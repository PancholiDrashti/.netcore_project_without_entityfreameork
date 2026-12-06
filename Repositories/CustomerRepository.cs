using InterviewEcommerce.Data;
using InterviewEcommerce.Models;
using MySqlConnector;

namespace InterviewEcommerce.Repositories;

public sealed class CustomerRepository : ICustomerRepository
{
    private readonly DBConnection _db;

    public CustomerRepository(DBConnection db)
    {
        _db = db;
    }

    public async Task<List<CustomerModel>> GetAllAsync(string search = "")
    {
        var customers = new List<CustomerModel>();
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();

        const string query = """
            SELECT id, name, email, mobile, address
            FROM customers
            WHERE name LIKE @search OR email LIKE @search OR mobile LIKE @search
            ORDER BY id DESC
            """;

        using var command = new MySqlCommand(query, connection);
        command.Parameters.AddWithValue("@search", $"%{search}%");
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            customers.Add(ReadCustomer(reader));
        }

        return customers;
    }

    public async Task<CustomerModel?> GetByIdAsync(int id)
    {
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();

        using var command = new MySqlCommand(
            "SELECT id, name, email, mobile, address FROM customers WHERE id = @id",
            connection);
        command.Parameters.AddWithValue("@id", id);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadCustomer(reader) : null;
    }

    public async Task<int> InsertAsync(CustomerModel customer)
    {
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();

        const string query = """
            INSERT INTO customers (name, email, mobile, address)
            VALUES (@name, @email, @mobile, @address)
            """;

        using var command = new MySqlCommand(query, connection);
        AddCustomerParameters(command, customer);
        return await command.ExecuteNonQueryAsync();
    }

    public async Task<int> UpdateAsync(CustomerModel customer)
    {
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();

        const string query = """
            UPDATE customers
            SET name = @name, email = @email, mobile = @mobile, address = @address
            WHERE id = @id
            """;

        using var command = new MySqlCommand(query, connection);
        AddCustomerParameters(command, customer);
        command.Parameters.AddWithValue("@id", customer.Id);
        return await command.ExecuteNonQueryAsync();
    }

    public async Task<int> DeleteAsync(int id)
    {
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();

        using var command = new MySqlCommand(
            @"DELETE FROM customers
              WHERE id = @id
              AND NOT EXISTS (
                  SELECT 1 FROM orders WHERE customer_id = @id
              )",
            connection);
        command.Parameters.AddWithValue("@id", id);
        return await command.ExecuteNonQueryAsync();
    }

    private static CustomerModel ReadCustomer(MySqlDataReader reader)
    {
        return new CustomerModel
        {
            Id = Convert.ToInt32(reader["id"]),
            Name = reader["name"].ToString()!,
            Email = reader["email"] == DBNull.Value ? null : reader["email"].ToString(),
            Mobile = reader["mobile"] == DBNull.Value ? null : reader["mobile"].ToString(),
            Address = reader["address"] == DBNull.Value ? null : reader["address"].ToString()
        };
    }

    private static void AddCustomerParameters(MySqlCommand command, CustomerModel customer)
    {
        command.Parameters.AddWithValue("@name", customer.Name);
        command.Parameters.AddWithValue("@email", (object?)customer.Email ?? DBNull.Value);
        command.Parameters.AddWithValue("@mobile", (object?)customer.Mobile ?? DBNull.Value);
        command.Parameters.AddWithValue("@address", (object?)customer.Address ?? DBNull.Value);
    }
}
