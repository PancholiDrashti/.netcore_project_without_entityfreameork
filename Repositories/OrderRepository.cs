using InterviewEcommerce.Data;
using InterviewEcommerce.Models;
using MySqlConnector;

namespace InterviewEcommerce.Repositories;

public sealed class OrderRepository : IOrderRepository
{
    private readonly DBConnection _db;

    public OrderRepository(DBConnection db)
    {
        _db = db;
    }

    public Task<List<OrderModel>> GetAllAsync()
    {
        return GetOrdersAsync(null);
    }

    public Task<List<OrderModel>> GetByCustomerAsync(int customerId)
    {
        return GetOrdersAsync(customerId);
    }

    private async Task<List<OrderModel>> GetOrdersAsync(int? customerId)
    {
        var orders = new List<OrderModel>();
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();

        var customerFilter = customerId.HasValue ? "WHERE o.customer_id = @customerId" : "";
        var query = $"""
            SELECT o.id, o.customer_id, c.name AS customer_name, o.order_date,
                   o.total_amount, o.status,
                   GROUP_CONCAT(CONCAT(p.product_name, ' x ', od.quantity)
                       ORDER BY od.id SEPARATOR ', ') AS products,
                   SUM(od.quantity) AS quantity
            FROM orders o
            INNER JOIN customers c ON c.id = o.customer_id
            INNER JOIN order_details od ON od.order_id = o.id
            INNER JOIN products p ON p.id = od.product_id
            {customerFilter}
            GROUP BY o.id, o.customer_id, c.name, o.order_date, o.total_amount, o.status
            ORDER BY o.id DESC
            """;

        using var command = new MySqlCommand(query, connection);
        if (customerId.HasValue)
        {
            command.Parameters.AddWithValue("@customerId", customerId.Value);
        }

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            orders.Add(new OrderModel
            {
                Id = Convert.ToInt32(reader["id"]),
                CustomerId = Convert.ToInt32(reader["customer_id"]),
                CustomerName = reader["customer_name"].ToString()!,
                ProductName = reader["products"].ToString()!,
                OrderDate = Convert.ToDateTime(reader["order_date"]),
                TotalAmount = Convert.ToDecimal(reader["total_amount"]),
                Quantity = Convert.ToInt32(reader["quantity"]),
                Status = reader["status"].ToString()!
            });
        }

        return orders;
    }

    public async Task PopulateChoicesAsync(OrderModel model)
    {
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();

        using (var customerCommand = new MySqlCommand(
            "SELECT id, name FROM customers ORDER BY name",
            connection))
        {
            await using var customerReader = await customerCommand.ExecuteReaderAsync();
            while (await customerReader.ReadAsync())
            {
                model.Customers.Add(new CustomerModel
                {
                    Id = Convert.ToInt32(customerReader["id"]),
                    Name = customerReader["name"].ToString()!
                });
            }
        }

        using var productCommand = new MySqlCommand(
            "SELECT id, product_name, price, quantity FROM products WHERE status = 1 AND quantity > 0 ORDER BY product_name",
            connection);
        await using var productReader = await productCommand.ExecuteReaderAsync();
        while (await productReader.ReadAsync())
        {
            model.Products.Add(new ProductModel
            {
                Id = Convert.ToInt32(productReader["id"]),
                ProductName = productReader["product_name"].ToString()!,
                Price = Convert.ToDecimal(productReader["price"]),
                Quantity = Convert.ToInt32(productReader["quantity"])
            });
        }
    }

    public async Task CreateAsync(OrderModel model)
    {
        await using var connection = _db.GetConnection();
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        var product = await LockProductAsync(connection, transaction, model.ProductId);
        if (product is null || !product.Value.IsActive)
        {
            throw new InvalidOperationException("The selected product is no longer available.");
        }

        if (product.Value.Quantity < model.Quantity)
        {
            throw new InvalidOperationException("There is not enough stock for this order.");
        }

        var total = product.Value.Price * model.Quantity;
        var orderId = await InsertOrderAsync(connection, transaction, model.CustomerId, total);
        await InsertOrderLineAsync(connection, transaction, orderId, model.ProductId, model.Quantity, product.Value.Price);
        await DecreaseStockAsync(connection, transaction, model.ProductId, model.Quantity);
        await transaction.CommitAsync();
    }

    public async Task CreateCartOrderAsync(int customerId, IReadOnlyDictionary<int, int> cart)
    {
        if (cart.Count == 0)
        {
            throw new InvalidOperationException("Your cart is empty.");
        }

        await using var connection = _db.GetConnection();
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        var lines = new List<CartOrderLine>();
        foreach (var item in cart.OrderBy(item => item.Key))
        {
            if (item.Value < 1)
            {
                throw new InvalidOperationException("Cart quantities must be at least one.");
            }

            var product = await LockProductAsync(connection, transaction, item.Key);
            if (product is null || !product.Value.IsActive)
            {
                throw new InvalidOperationException("A product in your cart is no longer available.");
            }

            if (product.Value.Quantity < item.Value)
            {
                throw new InvalidOperationException(
                    $"There is not enough stock for {product.Value.Name}. Update your cart and try again.");
            }

            lines.Add(new CartOrderLine(item.Key, item.Value, product.Value.Price));
        }

        var total = lines.Sum(line => line.Price * line.Quantity);
        var orderId = await InsertOrderAsync(connection, transaction, customerId, total);
        foreach (var line in lines)
        {
            await InsertOrderLineAsync(connection, transaction, orderId, line.ProductId, line.Quantity, line.Price);
            await DecreaseStockAsync(connection, transaction, line.ProductId, line.Quantity);
        }

        await transaction.CommitAsync();
    }

    private static async Task<(string Name, decimal Price, int Quantity, bool IsActive)?> LockProductAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        int productId)
    {
        const string query = """
            SELECT product_name, price, quantity, status
            FROM products
            WHERE id = @productId
            FOR UPDATE
            """;

        using var command = new MySqlCommand(query, connection, transaction);
        command.Parameters.AddWithValue("@productId", productId);
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        return (
            reader["product_name"].ToString()!,
            Convert.ToDecimal(reader["price"]),
            Convert.ToInt32(reader["quantity"]),
            Convert.ToBoolean(reader["status"]));
    }

    private static async Task<long> InsertOrderAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        int customerId,
        decimal total)
    {
        const string query = """
            INSERT INTO orders (customer_id, total_amount, status)
            VALUES (@customerId, @total, 'Pending')
            """;

        using var command = new MySqlCommand(query, connection, transaction);
        command.Parameters.AddWithValue("@customerId", customerId);
        command.Parameters.AddWithValue("@total", total);
        await command.ExecuteNonQueryAsync();
        return command.LastInsertedId;
    }

    private static async Task InsertOrderLineAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        long orderId,
        int productId,
        int quantity,
        decimal price)
    {
        const string query = """
            INSERT INTO order_details (order_id, product_id, quantity, price, subtotal)
            VALUES (@orderId, @productId, @quantity, @price, @subtotal)
            """;

        using var command = new MySqlCommand(query, connection, transaction);
        command.Parameters.AddWithValue("@orderId", orderId);
        command.Parameters.AddWithValue("@productId", productId);
        command.Parameters.AddWithValue("@quantity", quantity);
        command.Parameters.AddWithValue("@price", price);
        command.Parameters.AddWithValue("@subtotal", price * quantity);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task DecreaseStockAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        int productId,
        int quantity)
    {
        using var command = new MySqlCommand(
            "UPDATE products SET quantity = quantity - @quantity WHERE id = @productId AND quantity >= @quantity",
            connection,
            transaction);
        command.Parameters.AddWithValue("@quantity", quantity);
        command.Parameters.AddWithValue("@productId", productId);
        if (await command.ExecuteNonQueryAsync() != 1)
        {
            throw new InvalidOperationException("Stock changed while placing the order. Please try again.");
        }
    }

    private sealed record CartOrderLine(int ProductId, int Quantity, decimal Price);
}
