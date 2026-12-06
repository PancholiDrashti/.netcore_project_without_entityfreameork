using System.ComponentModel.DataAnnotations;

namespace InterviewEcommerce.Models;

public sealed class OrderModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Select a customer.")]
    public int CustomerId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Select a product.")]
    public int ProductId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least one.")]
    public int Quantity { get; set; } = 1;

    public string CustomerName { get; set; } = "";
    public string ProductName { get; set; } = "";
    public decimal Price { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime OrderDate { get; set; }

    public List<CustomerModel> Customers { get; set; } = new();
    public List<ProductModel> Products { get; set; } = new();
}
