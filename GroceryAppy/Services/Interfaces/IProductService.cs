using GroceryAppy.DTOs.Products;
using GroceryAppy.Models;

namespace GroceryAppy.Services.Interfaces;

public interface IProductService
{
    Task<PagedApiResponse<ProductResponseDto>> GetPagedAsync(int pageNumber, int pageSize);
    Task<ProductResponseDto?> GetByIdAsync(string id);
    Task<List<ProductResponseDto>> SearchByNameAsync(string name);
    Task<ProductResponseDto> CreateAsync(CreateProductDto productDto);
    Task<bool> UpdateAsync(string id, UpdateProductDto productDto);
    Task<bool> DeactivateAsync(string id);
}