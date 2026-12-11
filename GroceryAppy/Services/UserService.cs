using System.ComponentModel.DataAnnotations;
using System.Text;
using GroceryAppy.DTOs.Users;
using GroceryAppy.Models;
using GroceryAppy.Services.Interfaces;
using MongoDB.Bson;
using MongoDB.Driver;

namespace GroceryAppy.Services;

public class UserService : IUserService
{
    private readonly IMongoCollection<User> _users;

    public UserService(IMongoCollection<User> users)
    {
        _users = users;
    }

    public async Task<bool> CreateStoreOwnerAsync(
        CreateStoreOwnerDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var name = dto.Name?.Trim();
        var email = dto.Email?.Trim().ToLowerInvariant();
        var password = dto.Password;

        // Validate name
        if (string.IsNullOrWhiteSpace(name) ||
            name.Length < 2 ||
            name.Length > 100)
        {
            throw new ArgumentException(
                "Name must contain between 2 and 100 characters."
            );
        }

        // Validate email
        if (string.IsNullOrWhiteSpace(email) ||
            !new EmailAddressAttribute().IsValid(email))
        {
            throw new ArgumentException(
                "Please provide a valid email address."
            );
        }

        // Validate password
        if (string.IsNullOrWhiteSpace(password) ||
            password.Length < 8 ||
            Encoding.UTF8.GetByteCount(password) > 72)
        {
            throw new ArgumentException(
                "Password must be at least 8 characters and no more than 72 UTF-8 bytes."
            );
        }

        // Check whether email already exists
        var existingUser = await _users
            .Find(u => u.Email == email)
            .FirstOrDefaultAsync();

        if (existingUser != null)
        {
            throw new InvalidOperationException(
                "A user with this email already exists."
            );
        }

        var user = new User
        {
            Id = ObjectId.GenerateNewId().ToString(),
            Name = name,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Role = "StoreOwner",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            await _users.InsertOneAsync(user);
        }
        catch (MongoWriteException ex)
            when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            throw new InvalidOperationException(
                "A user with this email already exists."
            );
        }

        return true;
    }
}