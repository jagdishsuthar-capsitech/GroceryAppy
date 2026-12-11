using System.ComponentModel.DataAnnotations;

namespace GroceryAppy.DTOs.Stores;

public class CreateStoreDto
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(250, MinimumLength = 2)]
    public string Location { get; set; } = string.Empty;

    [Required]
    [Phone]
    public string Phone { get; set; } = string.Empty;

    [Url]
    public string? ImageUrl { get; set; }
}   