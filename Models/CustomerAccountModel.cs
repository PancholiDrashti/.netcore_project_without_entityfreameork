namespace InterviewEcommerce.Models;

public sealed class CustomerAccountModel
{
    public int CustomerId { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
}
