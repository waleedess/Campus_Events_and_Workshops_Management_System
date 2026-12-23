// Member 4
using System.ComponentModel.DataAnnotations;

namespace CampusEvents.Models;

public class CategoryInput
{
    [Required(ErrorMessage = "Enter a name.")]
    [StringLength(60, ErrorMessage = "Use at most {1} characters.")]
    public string Name { get; set; } = "";

    [StringLength(300, ErrorMessage = "Use at most {1} characters.")]
    [Display(Name = "Description (optional)")]
    public string? Description { get; set; }
}
