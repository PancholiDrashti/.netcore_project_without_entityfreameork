using System.ComponentModel.DataAnnotations;

namespace InterviewEcommerce.Models
{
    public class ProductModel
    {
        public int Id { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Select a category.")]
        public int CategoryId { get; set; }

        [Required, StringLength(150)]
        public string ProductName { get; set; } = "";

        [Range(0.01, 99999999)]
        public decimal Price { get; set; }

        [Range(0, int.MaxValue)]
        public int Quantity { get; set; }

        public string? Description { get; set; }

        public bool Status { get; set; } = true;

        public string? CategoryName { get; set; }

        public List<CategoryModel> Categories { get; set; } = new();
    }
}
