
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using GroceryAppy.DTOs.Stores;
using GroceryAppy.Models;
using GroceryAppy.Services.Interfaces;
using MongoDB.Bson;
using MongoDB.Driver;

namespace GroceryAppy.Services;

// Handles store creation, searching, updating and deactivation.
public class StoreService : IStoreService
{
    private readonly IMongoCollection<Store> _stores;
    private readonly IMongoCollection<User> _users;

    // Inject Stores and Users MongoDB collections.
    public StoreService(
        IMongoCollection<Store> stores,
        IMongoCollection<User> users)
    {
        _stores = stores;
        _users = users;
    }

    // Get all active stores with pagination.
    public async Task<PagedApiResponse<StoreResponseDto>> GetPagedAsync(
        int pageNumber,
        int pageSize)
    {
        // Validate pagination values.
        if (pageNumber < 1)
            throw new ArgumentOutOfRangeException(nameof(pageNumber));

        if (pageSize < 1 || pageSize > 100)
            throw new ArgumentOutOfRangeException(nameof(pageSize));

        long skip = ((long)pageNumber - 1) * pageSize;

        if (skip > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageNumber),
                "Requested page number is too large.");
        }

        // Retrieve only active stores.
        var filter = Builders<Store>.Filter.Eq(
            s => s.IsActive, true);

        long totalRecords = await _stores.CountDocumentsAsync(filter);

        var stores = await _stores
            .Find(filter)
            .SortBy(s => s.Name)
            .ThenBy(s => s.Id)
            .Skip((int)skip)
            .Limit(pageSize)
            .ToListAsync();

        return new PagedApiResponse<StoreResponseDto>
        {
            Items = stores.Select(MapToResponseDto).ToList(),
            TotalRecords = totalRecords,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    // Get one active store and optionally verify its owner.
    public async Task<StoreResponseDto?> GetByIdAsync(
        string id,
        string? ownerId = null)
    {
        if (!TryNormalizeObjectId(id, out var normalizedId))
            return null;

        var filter = Builders<Store>.Filter.And(
            Builders<Store>.Filter.Eq(s => s.Id, normalizedId),
            Builders<Store>.Filter.Eq(s => s.IsActive, true)
        );

        // Apply ownership filtering for StoreOwners.
        if (ownerId != null)
        {
            if (!TryNormalizeObjectId(ownerId, out var normalizedOwnerId))
                return null;

            filter &= Builders<Store>.Filter.Eq(
                s => s.OwnerId, normalizedOwnerId);
        }

        var store = await _stores
            .Find(filter)
            .FirstOrDefaultAsync();

        return store == null ? null : MapToResponseDto(store);
    }

    // Get all active stores belonging to one StoreOwner.
    public async Task<List<StoreResponseDto>> GetByOwnerIdAsync(
        string ownerId)
    {
        if (!TryNormalizeObjectId(ownerId, out var normalizedOwnerId))
            return [];

        var filter = Builders<Store>.Filter.And(
            Builders<Store>.Filter.Eq(
                s => s.OwnerId, normalizedOwnerId),
            Builders<Store>.Filter.Eq(s => s.IsActive, true)
        );

        var stores = await _stores
            .Find(filter)
            .SortBy(s => s.Name)
            .ThenBy(s => s.Id)
            .ToListAsync();

        return stores.Select(MapToResponseDto).ToList();
    }

    // Search active stores by name.
    public async Task<List<StoreResponseDto>> SearchByNameAsync(
        string name,
        string? ownerId = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            return [];

        var filters = new List<FilterDefinition<Store>>
        {
            Builders<Store>.Filter.Eq(s => s.IsActive, true),

            // Escape input before using it in a regular expression.
            Builders<Store>.Filter.Regex(
                s => s.Name,
                new BsonRegularExpression(
                    Regex.Escape(name.Trim()), "i"))
        };

        // Restrict search results to the authenticated owner.
        if (ownerId != null)
        {
            if (!TryNormalizeObjectId(ownerId, out var normalizedOwnerId))
                return [];

            filters.Add(Builders<Store>.Filter.Eq(
                s => s.OwnerId, normalizedOwnerId));
        }

        var stores = await _stores
            .Find(Builders<Store>.Filter.And(filters))
            .SortBy(s => s.Name)
            .ThenBy(s => s.Id)
            .Limit(50)
            .ToListAsync();

        return stores.Select(MapToResponseDto).ToList();
    }

    // Create a store for an existing active StoreOwner.
    public async Task<StoreResponseDto> CreateAsync(
        CreateStoreDto storeDto,
        string ownerId)
    {
        ArgumentNullException.ThrowIfNull(storeDto);

        if (!TryNormalizeObjectId(ownerId, out var normalizedOwnerId))
            throw new ArgumentException("Invalid owner ID.");

        // Validate store details before saving.
        ValidateStoreFields(
            storeDto.Name,
            storeDto.Location,
            storeDto.Phone,
            storeDto.ImageUrl
        );

        // Only active StoreOwner accounts can own stores.
        var ownerFilter = Builders<User>.Filter.And(
            Builders<User>.Filter.Eq(u => u.Id, normalizedOwnerId),
            Builders<User>.Filter.Eq(u => u.IsActive, true),
            Builders<User>.Filter.Eq(u => u.Role, "StoreOwner")
        );

        var owner = await _users
            .Find(ownerFilter)
            .FirstOrDefaultAsync();

        if (owner == null)
        {
            throw new ArgumentException(
                "An active StoreOwner account was not found.");
        }

        var store = new Store
        {
            Id = ObjectId.GenerateNewId().ToString(),
            Name = storeDto.Name.Trim(),
            Location = storeDto.Location.Trim(),
            Phone = storeDto.Phone.Trim(),
            ImageUrl = NormalizeImageUrl(storeDto.ImageUrl),
            OwnerId = normalizedOwnerId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        // Insert the new store into MongoDB.
        await _stores.InsertOneAsync(store);

        return MapToResponseDto(store);
    }

    // Update an active store without changing its owner.
    public async Task<bool> UpdateAsync(
        string id,
        UpdateStoreDto storeDto,
        string? ownerId = null)
    {
        ArgumentNullException.ThrowIfNull(storeDto);

        if (!TryNormalizeObjectId(id, out var normalizedId))
            return false;

        // Validate updated store details.
        ValidateStoreFields(
            storeDto.Name,
            storeDto.Location,
            storeDto.Phone,
            storeDto.ImageUrl
        );

        var filter = Builders<Store>.Filter.And(
            Builders<Store>.Filter.Eq(s => s.Id, normalizedId),
            Builders<Store>.Filter.Eq(s => s.IsActive, true)
        );

        // StoreOwners can update only their own stores.
        if (ownerId != null)
        {
            if (!TryNormalizeObjectId(ownerId, out var normalizedOwnerId))
                return false;

            filter &= Builders<Store>.Filter.Eq(
                s => s.OwnerId, normalizedOwnerId);
        }

        var update = Builders<Store>.Update
            .Set(s => s.Name, storeDto.Name.Trim())
            .Set(s => s.Location, storeDto.Location.Trim())
            .Set(s => s.Phone, storeDto.Phone.Trim())
            .Set(s => s.ImageUrl, NormalizeImageUrl(storeDto.ImageUrl));

        var result = await _stores.UpdateOneAsync(filter, update);

        return result.MatchedCount > 0;
    }

    // Soft-delete a store instead of permanently deleting it.
    public async Task<bool> DeactivateAsync(string id)
    {
        if (!TryNormalizeObjectId(id, out var normalizedId))
            return false;

        var filter = Builders<Store>.Filter.And(
            Builders<Store>.Filter.Eq(s => s.Id, normalizedId),
            Builders<Store>.Filter.Eq(s => s.IsActive, true)
        );

        var update = Builders<Store>.Update
            .Set(s => s.IsActive, false);

        var result = await _stores.UpdateOneAsync(filter, update);

        return result.MatchedCount > 0;
    }

    // Validate store name, location, phone and image URL.
    private static void ValidateStoreFields(
        string? name,
        string? location,
        string? phone,
        string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(name) ||
            name.Trim().Length < 2 ||
            name.Trim().Length > 100)
        {
            throw new ArgumentException(
                "Store name must contain between 2 and 100 characters.");
        }

        if (string.IsNullOrWhiteSpace(location) ||
            location.Trim().Length < 2 ||
            location.Trim().Length > 250)
        {
            throw new ArgumentException(
                "Store location must contain between 2 and 250 characters.");
        }

        if (string.IsNullOrWhiteSpace(phone) ||
            phone.Trim().Length > 30 ||
            !new PhoneAttribute().IsValid(phone.Trim()))
        {
            throw new ArgumentException(
                "Please provide a valid store phone number.");
        }

        // Image URL is optional, but must use HTTP or HTTPS when provided.
        if (!string.IsNullOrWhiteSpace(imageUrl))
        {
            if (!Uri.TryCreate(
                    imageUrl.Trim(),
                    UriKind.Absolute,
                    out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp &&
                 uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new ArgumentException(
                    "Please provide a valid HTTP or HTTPS image URL.");
            }
        }
    }

    // Normalize optional image URLs.
    private static string? NormalizeImageUrl(string? imageUrl)
    {
        return string.IsNullOrWhiteSpace(imageUrl)
            ? null
            : imageUrl.Trim();
    }

    // Validate and normalize MongoDB ObjectIds.
    private static bool TryNormalizeObjectId(
        string? id,
        out string normalizedId)
    {
        normalizedId = string.Empty;

        if (!ObjectId.TryParse(id, out var objectId))
            return false;

        normalizedId = objectId.ToString();
        return true;
    }

    // Convert Store model into a safe API response.
    private static StoreResponseDto MapToResponseDto(Store store)
    {
        return new StoreResponseDto
        {
            Id = store.Id,
            Name = store.Name,
            Location = store.Location,
            Phone = store.Phone,
            ImageUrl = store.ImageUrl,
            OwnerId = store.OwnerId,
            IsActive = store.IsActive,
            CreatedAt = store.CreatedAt
        };
    }
}
