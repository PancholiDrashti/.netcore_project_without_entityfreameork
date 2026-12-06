using InterviewEcommerce.Data;
using InterviewEcommerce.Models;
using MySqlConnector;

namespace InterviewEcommerce.Repositories;

public sealed class AccountRepository : IAccountRepository
{
    private readonly DBConnection _db;

    public AccountRepository(DBConnection db)
    {
        _db = db;
    }

    public async Task<bool> HasUsersAsync()
    {
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();

        using var command = new MySqlCommand("SELECT EXISTS(SELECT 1 FROM users)", connection);
        return Convert.ToBoolean(await command.ExecuteScalarAsync());
    }

    public async Task<AdminUserModel?> GetByEmailAsync(string email)
    {
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();

        const string query = """
            SELECT id, name, email, password, role
            FROM users
            WHERE email = @email
            LIMIT 1
            """;

        using var command = new MySqlCommand(query, connection);
        command.Parameters.AddWithValue("@email", email);

        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new AdminUserModel
        {
            Id = Convert.ToInt32(reader["id"]),
            Name = reader["name"].ToString()!,
            Email = reader["email"].ToString()!,
            PasswordHash = reader["password"].ToString()!,
            Role = reader["role"].ToString() ?? "Admin"
        };
    }

    public async Task<bool> CreateInitialAdminAsync(AdminUserModel user)
    {
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        using var countCommand = new MySqlCommand(
            "SELECT COUNT(*) FROM users",
            connection,
            transaction);

        if (Convert.ToInt64(await countCommand.ExecuteScalarAsync()) != 0)
        {
            await transaction.RollbackAsync();
            return false;
        }

        const string query = """
            INSERT INTO users (name, email, password, role)
            VALUES (@name, @email, @password, 'Admin')
            """;

        using var command = new MySqlCommand(query, connection, transaction);
        command.Parameters.AddWithValue("@name", user.Name);
        command.Parameters.AddWithValue("@email", user.Email);
        command.Parameters.AddWithValue("@password", user.PasswordHash);
        await command.ExecuteNonQueryAsync();
        user.Id = Convert.ToInt32(command.LastInsertedId);
        await transaction.CommitAsync();
        return true;
    }
}
