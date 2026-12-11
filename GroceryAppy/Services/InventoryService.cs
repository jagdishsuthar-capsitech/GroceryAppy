using GroceryAppy.DTOs.Inventory;
using GroceryAppy.Models;
using GroceryAppy.Services.Interfaces;
using MongoDB.Bson;
using MongoDB.Driver;

namespace GroceryAppy.Services;

public class InventoryService : IInventoryService
{
    private readonly IMongoCollection<Inventory> _inventory;
    private readonly IMongoCollection<Product> _products;
    private readonly IMongoCollection<Store> _stores;

    public InventoryService(
        IMongoCollection<Inventory> inventory,
        IMongoCollection<Product> products,
        IMongoCollection<Store> stores)
    {
        _inventory = inventory;
        _products = products;
        _stores = stores;
    }

    // Create inventory for a store
    public async Task<InventoryResponseDto> CreateAsync(
        CreateInventoryDto dto,
        string? ownerId = null)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (!ObjectId.TryParse(dto.StoreId, out _))
            throw new ArgumentException("Invalid Store ID.");

        if (!ObjectId.TryParse(dto.ProductId, out _))
            throw new ArgumentException("Invalid Product ID.");

        if (dto.Price < 0.01m || dto.Price > 999999m)
            throw new ArgumentException(
                "Price must be between 0.01 and 999999.");

        if (dto.Stock < 0)
            throw new ArgumentException("Stock cannot be negative.");

        // Verify store exists, is active, and belongs to the owner if supplied.
        var store = await GetAccessibleStoreAsync(dto.StoreId, ownerId);

        if (store == null)
            throw new KeyNotFoundException(
                "Store not found or you do not have access to this store.");

        // Verify active product
        var product = await _products.Find(
            p => p.Id == dto.ProductId && p.IsActive
        ).FirstOrDefaultAsync();

        if (product == null)
            throw new KeyNotFoundException(
                "Product does not exist or is inactive.");

        // Check duplicate inventory
        var existingInventory = await _inventory.Find(
            i => i.StoreId == dto.StoreId &&
                 i.ProductId == dto.ProductId
        ).FirstOrDefaultAsync();

        if (existingInventory != null)
            throw new InvalidOperationException(
                "This product already exists in this store's inventory.");

        var inventory = new Inventory
        {
            Id = ObjectId.GenerateNewId().ToString(),
            StoreId = dto.StoreId,
            ProductId = dto.ProductId,
            Price = dto.Price,
            Stock = dto.Stock,
            UpdatedAt = DateTime.UtcNow
        };

        try
        {
            await _inventory.InsertOneAsync(inventory);
        }
        catch (MongoWriteException ex)
            when (ex.WriteError?.Code == 11000)
        {
            throw new InvalidOperationException(
                "This product already exists in this store's inventory.",
                ex);
        }

        return MapToResponseDto(inventory);
    }

    // Get inventory by ID
    public async Task<InventoryResponseDto?> GetByIdAsync(
        string id,
        string? ownerId = null)
    {
        if (!ObjectId.TryParse(id, out _))
            throw new ArgumentException("Invalid Inventory ID.");

        var inventory = await _inventory.Find(
            i => i.Id == id
        ).FirstOrDefaultAsync();

        if (inventory == null)
            return null;

        var store = await GetAccessibleStoreAsync(
            inventory.StoreId, ownerId);

        // Return null for inaccessible inventory to avoid exposing its existence.
        if (store == null)
            return null;

        return MapToResponseDto(inventory);
    }

    // Get all inventory for a store
    public async Task<List<InventoryResponseDto>> GetByStoreIdAsync(
        string storeId,
        string? ownerId = null)
    {
        if (!ObjectId.TryParse(storeId, out _))
            throw new ArgumentException("Invalid Store ID.");

        var store = await GetAccessibleStoreAsync(storeId, ownerId);

        if (store == null)
            throw new KeyNotFoundException(
                "Store not found or you do not have access to this store.");

        var inventoryItems = await _inventory.Find(
            i => i.StoreId == storeId
        ).ToListAsync();

        return inventoryItems
            .Select(MapToResponseDto)
            .ToList();
    }

    // Update price and stock
    public async Task<bool> UpdateAsync(
        string id,
        UpdateInventoryDto dto,
        string? ownerId = null)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (!ObjectId.TryParse(id, out _))
            throw new ArgumentException("Invalid Inventory ID.");

        if (dto.Price < 0.01m || dto.Price > 999999m)
            throw new ArgumentException("Invalid product price.");

        if (dto.Stock < 0)
            throw new ArgumentException("Stock cannot be negative.");

        var inventory = await _inventory.Find(
            i => i.Id == id
        ).FirstOrDefaultAsync();

        if (inventory == null)
            return false;

        var store = await GetAccessibleStoreAsync(
            inventory.StoreId, ownerId);

        if (store == null)
            return false;

        var filter = Builders<Inventory>.Filter.Eq(
            i => i.Id, id);

        var update = Builders<Inventory>.Update
            .Set(i => i.Price, dto.Price)
            .Set(i => i.Stock, dto.Stock)
            .Set(i => i.UpdatedAt, DateTime.UtcNow);

        var result = await _inventory.UpdateOneAsync(filter, update);

        return result.MatchedCount > 0;
    }

    // Delete inventory only; the global Product remains unchanged.
    public async Task<bool> DeleteAsync(
        string id,
        string? ownerId = null)
    {
        if (!ObjectId.TryParse(id, out _))
            throw new ArgumentException("Invalid Inventory ID.");

        var inventory = await _inventory.Find(
            i => i.Id == id
        ).FirstOrDefaultAsync();

        if (inventory == null)
            return false;

        var store = await GetAccessibleStoreAsync(
            inventory.StoreId, ownerId);

        if (store == null)
            return false;

        var result = await _inventory.DeleteOneAsync(
            i => i.Id == id);

        return result.DeletedCount > 0;
    }

    // Verify that a store is active and accessible to the caller.
    private async Task<Store?> GetAccessibleStoreAsync(
        string storeId,
        string? ownerId)
    {
        var filter = Builders<Store>.Filter.And(
            Builders<Store>.Filter.Eq(s => s.Id, storeId),
            Builders<Store>.Filter.Eq(s => s.IsActive, true)
        );

        // If ownerId is provided, restrict access to that owner.
        if (ownerId != null)
        {
            if (!ObjectId.TryParse(ownerId, out _))
                throw new ArgumentException("Invalid Owner ID.");

            filter &= Builders<Store>.Filter.Eq(
                s => s.OwnerId, ownerId);
        }

        return await _stores.Find(filter).FirstOrDefaultAsync();
    }

    // Convert Inventory model to response DTO
    private static InventoryResponseDto MapToResponseDto(
        Inventory inventory)
    {
        return new InventoryResponseDto
        {
            Id = inventory.Id,
            StoreId = inventory.StoreId,
            ProductId = inventory.ProductId,
            Price = inventory.Price,
            Stock = inventory.Stock,
            UpdatedAt = inventory.UpdatedAt
        };
    }
}