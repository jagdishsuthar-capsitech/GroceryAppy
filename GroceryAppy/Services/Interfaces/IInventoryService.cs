using GroceryAppy.DTOs.Inventory;

namespace GroceryAppy.Services.Interfaces;

public interface IInventoryService
{
    Task<InventoryResponseDto> CreateAsync(CreateInventoryDto dto, string? ownerId = null);
    Task<InventoryResponseDto?> GetByIdAsync(string id, string? ownerId = null);
    Task<List<InventoryResponseDto>> GetByStoreIdAsync(string storeId, string? ownerId = null);
    Task<bool> UpdateAsync(string id, UpdateInventoryDto dto, string? ownerId = null);
    Task<bool> DeleteAsync(string id, string? ownerId = null);
}