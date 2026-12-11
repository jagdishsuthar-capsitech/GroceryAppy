namespace GroceryAppy.DTOs.Inventory;

public class InventoryResponseDto
{
    public string Id { get; set; } = string.Empty;
    public string StoreId { get; set; } = string.Empty;
    public string ProductId { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public DateTime UpdatedAt { get; set; }
}