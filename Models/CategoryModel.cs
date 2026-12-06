using System.ComponentModel.DataAnnotations;

namespace InterviewEcommerce.Models
{
    public class CategoryModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Category name is required")]
        [StringLength(100)]
        public string CategoryName { get; set; } = "";

        public string? Description { get; set; }

        public bool Status { get; set; } = true;
    }
}
