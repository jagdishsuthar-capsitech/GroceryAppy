using GroceryAppy.DTOs.Stores;
using GroceryAppy.Models;

namespace GroceryAppy.Services.Interfaces;

public interface IStoreService
{
    Task<PagedApiResponse<StoreResponseDto>> GetPagedAsync(int pageNumber, int pageSize);
    Task<StoreResponseDto?> GetByIdAsync(string id, string? ownerId = null);
    Task<List<StoreResponseDto>> GetByOwnerIdAsync(string ownerId);
    Task<List<StoreResponseDto>> SearchByNameAsync(string name, string? ownerId = null);
    Task<StoreResponseDto> CreateAsync(CreateStoreDto storeDto, string ownerId);
    Task<bool> UpdateAsync(string id, UpdateStoreDto storeDto, string? ownerId = null);
    Task<bool> DeactivateAsync(string id);
}