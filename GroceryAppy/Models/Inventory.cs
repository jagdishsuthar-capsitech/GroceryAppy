using System;
using System.ComponentModel.DataAnnotations;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace GroceryAppy.Models;

public class Inventory
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;

    [BsonRepresentation(BsonType.ObjectId)]
    [Required]
    public string StoreId { get; set; } = string.Empty;

    [BsonRepresentation(BsonType.ObjectId)]
    [Required]
    public string ProductId { get; set; } = string.Empty;

    [BsonRepresentation(BsonType.Decimal128)]
    [Range(typeof(decimal), "0.01", "999999")]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue)]
    public int Stock { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}