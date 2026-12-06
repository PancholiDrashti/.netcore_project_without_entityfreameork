using InterviewEcommerce.Data;
using InterviewEcommerce.Models;
using MySqlConnector;

namespace InterviewEcommerce.Repositories;

public sealed class CustomerAccountRepository : ICustomerAccountRepository
{
    private readonly DBConnection _db;

    public CustomerAccountRepository(DBConnection db)
    {
        _db = db;
    }

    public async Task<CustomerAccountModel?> GetByEmailAsync(string email)
    {
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();

        const string query = """
            SELECT c.id AS customer_id, c.name, a.email, a.password_hash
            FROM customer_accounts a
            INNER JOIN customers c ON c.id = a.customer_id
            WHERE a.email = @email
            LIMIT 1
            """;

        using var command = new MySqlCommand(query, connection);
        command.Parameters.AddWithValue("@email", email);
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new CustomerAccountModel
        {
            CustomerId = Convert.ToInt32(reader["customer_id"]),
            Name = reader["name"].ToString()!,
            Email = reader["email"].ToString()!,
            PasswordHash = reader["password_hash"].ToString()!
        };
    }

    public async Task<int> RegisterAsync(RegisterModel model, string passwordHash)
    {
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        const string customerQuery = """
            INSERT INTO customers (name, email, mobile, address)
            VALUES (@name, @email, @mobile, @address)
            """;

        long customerId;
        using (var customerCommand = new MySqlCommand(customerQuery, connection, transaction))
        {
            customerCommand.Parameters.AddWithValue("@name", model.Name.Trim());
            customerCommand.Parameters.AddWithValue("@email", model.Email.Trim());
            customerCommand.Parameters.AddWithValue("@mobile", (object?)model.Mobile ?? DBNull.Value);
            customerCommand.Parameters.AddWithValue("@address", (object?)model.Address ?? DBNull.Value);
            await customerCommand.ExecuteNonQueryAsync();
            customerId = customerCommand.LastInsertedId;
        }

        const string accountQuery = """
            INSERT INTO customer_accounts (customer_id, email, password_hash)
            VALUES (@customerId, @email, @passwordHash)
            """;

        using (var accountCommand = new MySqlCommand(accountQuery, connection, transaction))
        {
            accountCommand.Parameters.AddWithValue("@customerId", customerId);
            accountCommand.Parameters.AddWithValue("@email", model.Email.Trim());
            accountCommand.Parameters.AddWithValue("@passwordHash", passwordHash);
            await accountCommand.ExecuteNonQueryAsync();
        }

        await transaction.CommitAsync();
        return Convert.ToInt32(customerId);
    }
}
