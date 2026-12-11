using System.ComponentModel.DataAnnotations;

namespace GroceryAppy.DTOs.Products;

public class UpdateProductDto
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Category { get; set; } = string.Empty;

    [StringLength(300)]
    public string Description { get; set; } = string.Empty;
    
    [Url]
    public string? ImageUrl { get; set; }
}