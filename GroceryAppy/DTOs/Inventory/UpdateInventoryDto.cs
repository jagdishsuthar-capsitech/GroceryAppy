using System.ComponentModel.DataAnnotations;

namespace GroceryAppy.DTOs.Inventory;

public class UpdateInventoryDto
{
    [Range(typeof(decimal), "0.01", "999999")]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue)]
    public int Stock { get; set; }
}