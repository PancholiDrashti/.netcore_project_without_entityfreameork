namespace InterviewEcommerce.Models;

public sealed class CartViewModel
{
    public List<CartLineModel> Items { get; set; } = new();
    public decimal Total => Items.Sum(item => item.Subtotal);
}
