using System.ComponentModel.DataAnnotations;

namespace InterviewEcommerce.Models;

public sealed class CustomerModel
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = "";

    [EmailAddress, StringLength(150)]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Mobile number is required.")]
    [RegularExpression(@"^[0-9]{10}$", ErrorMessage = "Enter exactly 10 digits.")]
    public string? Mobile { get; set; }

    public string? Address { get; set; }
}