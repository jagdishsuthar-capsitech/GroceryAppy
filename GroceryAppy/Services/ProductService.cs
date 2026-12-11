
using System.Text.RegularExpressions;
using GroceryAppy.DTOs.Products;
using GroceryAppy.Models;
using GroceryAppy.Services.Interfaces;
using MongoDB.Bson;
using MongoDB.Driver;

namespace GroceryAppy.Services;

// Implements all product operations defined in IProductService.
public class ProductService : IProductService
{
    private readonly IMongoCollection<Product> _products;

    // Inject the Products MongoDB collection.
    public ProductService(IMongoCollection<Product> products)
    {
        _products = products;
    }

    // Get active products with pagination.
    public async Task<PagedApiResponse<ProductResponseDto>> GetPagedAsync(
        int pageNumber,
        int pageSize)
    {
        if (pageNumber < 1)
            throw new ArgumentOutOfRangeException(nameof(pageNumber));

        if (pageSize < 1 || pageSize > 100)
            throw new ArgumentOutOfRangeException(nameof(pageSize));

        long skip = ((long)pageNumber - 1) * pageSize;

        if (skip > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(pageNumber));

        var filter = Builders<Product>.Filter.Eq(
            p => p.IsActive, true);

        long totalRecords = await _products.CountDocumentsAsync(filter);

        var products = await _products
            .Find(filter)
            .SortBy(p => p.Name)
            .ThenBy(p => p.Id)
            .Skip((int)skip)
            .Limit(pageSize)
            .ToListAsync();

        return new PagedApiResponse<ProductResponseDto>
        {
            Items = products.Select(MapToResponseDto).ToList(),
            TotalRecords = totalRecords,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    // Get one active product by ID.
    public async Task<ProductResponseDto?> GetByIdAsync(string id)
    {
        if (!ObjectId.TryParse(id, out _))
            return null;

        var filter = Builders<Product>.Filter.And(
            Builders<Product>.Filter.Eq(p => p.Id, id),
            Builders<Product>.Filter.Eq(p => p.IsActive, true)
        );

        var product = await _products
            .Find(filter)
            .FirstOrDefaultAsync();

        return product == null ? null : MapToResponseDto(product);
    }

    // Search active products by name.
    public async Task<List<ProductResponseDto>> SearchByNameAsync(
        string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return [];

        var safeName = Regex.Escape(name.Trim());

        var filter = Builders<Product>.Filter.And(
            Builders<Product>.Filter.Eq(p => p.IsActive, true),
            Builders<Product>.Filter.Regex(
                p => p.Name,
                new BsonRegularExpression(safeName, "i")
            )
        );

        var products = await _products
            .Find(filter)
            .SortBy(p => p.Name)
            .ThenBy(p => p.Id)
            .Limit(20)
            .ToListAsync();

        return products.Select(MapToResponseDto).ToList();
    }

    // Create a globally shared product.
    public async Task<ProductResponseDto> CreateAsync(
        CreateProductDto productDto)
    {
        ArgumentNullException.ThrowIfNull(productDto);

        ValidateProductFields(
            productDto.Name,
            productDto.Category,
            productDto.Description
        );

        var product = new Product
        {
            Id = ObjectId.GenerateNewId().ToString(),
            Name = productDto.Name.Trim(),
            Category = productDto.Category.Trim(),
            Description = productDto.Description?.Trim() ?? string.Empty,
            ImageUrl = NormalizeImageUrl(productDto.ImageUrl),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _products.InsertOneAsync(product);

        return MapToResponseDto(product);
    }

    // Update an existing active product.
    public async Task<bool> UpdateAsync(
        string id,
        UpdateProductDto productDto)
    {
        ArgumentNullException.ThrowIfNull(productDto);

        if (!ObjectId.TryParse(id, out _))
            return false;

        ValidateProductFields(
            productDto.Name,
            productDto.Category,
            productDto.Description
        );

        var filter = Builders<Product>.Filter.And(
            Builders<Product>.Filter.Eq(p => p.Id, id),
            Builders<Product>.Filter.Eq(p => p.IsActive, true)
        );

        var update = Builders<Product>.Update
            .Set(p => p.Name, productDto.Name.Trim())
            .Set(p => p.Category, productDto.Category.Trim())
            .Set(p => p.Description,
                productDto.Description?.Trim() ?? string.Empty)
            .Set(p => p.ImageUrl,
                NormalizeImageUrl(productDto.ImageUrl));

        var result = await _products.UpdateOneAsync(filter, update);

        return result.MatchedCount > 0;
    }

    // Deactivate a product without permanently deleting it.
    public async Task<bool> DeactivateAsync(string id)
    {
        if (!ObjectId.TryParse(id, out _))
            return false;

        var filter = Builders<Product>.Filter.And(
            Builders<Product>.Filter.Eq(p => p.Id, id),
            Builders<Product>.Filter.Eq(p => p.IsActive, true)
        );

        var update = Builders<Product>.Update
            .Set(p => p.IsActive, false);

        var result = await _products.UpdateOneAsync(filter, update);

        return result.MatchedCount > 0;
    }

    // Validate product information.
    private static void ValidateProductFields(
        string? name,
        string? category,
        string? description)
    {
        if (string.IsNullOrWhiteSpace(name) ||
            name.Trim().Length < 2 ||
            name.Trim().Length > 100)
        {
            throw new ArgumentException(
                "Product name must contain between 2 and 100 characters.");
        }

        if (string.IsNullOrWhiteSpace(category) ||
            category.Trim().Length < 2 ||
            category.Trim().Length > 100)
        {
            throw new ArgumentException(
                "Product category must contain between 2 and 100 characters.");
        }

        if (description?.Length > 300)
        {
            throw new ArgumentException(
                "Product description cannot exceed 300 characters.");
        }
    }

    // Normalize an optional image URL.
    private static string? NormalizeImageUrl(string? imageUrl)
    {
        return string.IsNullOrWhiteSpace(imageUrl)
            ? null
            : imageUrl.Trim();
    }

    // Convert the database model into a safe response DTO.
    private static ProductResponseDto MapToResponseDto(Product product)
    {
        return new ProductResponseDto
        {
            Id = product.Id,
            Name = product.Name,
            Category = product.Category,
            Description = product.Description,
            ImageUrl = product.ImageUrl,
            IsActive = product.IsActive,
            CreatedAt = product.CreatedAt
        };
    }
}
