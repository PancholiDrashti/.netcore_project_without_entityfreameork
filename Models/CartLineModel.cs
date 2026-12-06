namespace InterviewEcommerce.Models;

public sealed class CartLineModel
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int Quantity { get; set; }
    public int AvailableQuantity { get; set; }
    public bool IsAvailable { get; set; }
    public decimal Subtotal => Price * Quantity;
}
