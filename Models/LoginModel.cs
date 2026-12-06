using System.ComponentModel.DataAnnotations;

namespace InterviewEcommerce.Models;

public sealed class LoginModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = "";
}