using GroceryAppy.Models;
using MongoDB.Driver;

namespace GroceryAppy.Data;

public static class MongoDbIndexes
{
    public static async Task CreateIndexesAsync(IMongoDatabase database)
    {
        ArgumentNullException.ThrowIfNull(database);

        // Users: email must be unique. Existing duplicate emails must be resolved
        // before MongoDB can create this unique index.
        var users = database.GetCollection<User>("Users");
        var emailIndex = new CreateIndexModel<User>(
            Builders<User>.IndexKeys.Ascending(user => user.Email),
            new CreateIndexOptions
            {
                Unique = true,
                Name = "UX_Users_Email"
            });
        await CreateIndexWithContextAsync(users, emailIndex, "Users", "UX_Users_Email");

        // Products: names may be duplicated, so this index is intentionally non-unique.
        var products = database.GetCollection<Product>("Products");
        var productNameIndex = new CreateIndexModel<Product>(
            Builders<Product>.IndexKeys.Ascending(product => product.Name),
            new CreateIndexOptions
            {
                Unique = false,
                Name = "IX_Products_Name"
            });
        await CreateIndexWithContextAsync(products, productNameIndex, "Products", "IX_Products_Name");

        // Stores: one owner may have multiple stores.
        var stores = database.GetCollection<Store>("Stores");
        var ownerIdIndex = new CreateIndexModel<Store>(
            Builders<Store>.IndexKeys.Ascending(store => store.OwnerId),
            new CreateIndexOptions
            {
                Unique = false,
                Name = "IX_Stores_OwnerId"
            });
        await CreateIndexWithContextAsync(stores, ownerIdIndex, "Stores", "IX_Stores_OwnerId");

        // Inventory: exactly one inventory document per StoreId + ProductId pair.
        var inventory = database.GetCollection<Inventory>("Inventory");
        var inventoryIndex = new CreateIndexModel<Inventory>(
            Builders<Inventory>.IndexKeys
                .Ascending(item => item.StoreId)
                .Ascending(item => item.ProductId),
            new CreateIndexOptions
            {
                Unique = true,
                Name = "UX_Inventory_StoreId_ProductId"
            });
        await CreateIndexWithContextAsync(
            inventory, inventoryIndex, "Inventory", "UX_Inventory_StoreId_ProductId");
    }

    private static async Task CreateIndexWithContextAsync<TDocument>(
        IMongoCollection<TDocument> collection,
        CreateIndexModel<TDocument> index,
        string collectionName,
        string indexName)
    {
        try
        {
            await collection.Indexes.CreateOneAsync(index);
        }
        catch (MongoException exception)
        {
            throw new InvalidOperationException(
                $"Failed to create MongoDB index '{indexName}' on collection '{collectionName}'. " +
                "Check the inner MongoDB exception for the exact server error. " +
                "No documents were deleted by this operation.",
                exception);
        }
    }
}
