using System.ComponentModel.DataAnnotations;
using System.Text;
using GroceryAppy.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;

namespace GroceryAppy.Data;

// Creates the first Admin account during application startup.
public static class AdminSeeder
{
    public static async Task SeedAsync(
        IMongoCollection<User> users,
        IConfiguration configuration,
        ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(users);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(logger);

        // Read initial Admin details from appsettings.json.
        var adminSection = configuration.GetSection("InitialAdmin");

        string? name = adminSection["Name"];
        string? email = adminSection["Email"];
        string? password = adminSection["Password"];

        // Skip seeding when initial Admin configuration is absent.
        if (string.IsNullOrWhiteSpace(name) &&
            string.IsNullOrWhiteSpace(email) &&
            string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning(
                "Initial Admin configuration is missing. Admin seeding skipped.");

            return;
        }

        // Require all three configuration values.
        if (string.IsNullOrWhiteSpace(name) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "InitialAdmin configuration requires Name, Email and Password.");
        }

        name = name.Trim();
        email = email.Trim().ToLowerInvariant();

        // Validate Admin name.
        if (name.Length < 2 || name.Length > 100)
        {
            throw new InvalidOperationException(
                "Initial Admin name must contain between 2 and 100 characters.");
        }

        // Validate Admin email.
        if (!new EmailAddressAttribute().IsValid(email))
        {
            throw new InvalidOperationException(
                "Initial Admin email is invalid.");
        }

        // Validate password according to the application's BCrypt limits.
        if (password.Length < 8 ||
            Encoding.UTF8.GetByteCount(password) > 72)
        {
            throw new InvalidOperationException(
                "Initial Admin password must be at least 8 characters " +
                "and no more than 72 UTF-8 bytes.");
        }

        // Check whether this email already exists.
        var existingUser = await users
            .Find(user => user.Email == email)
            .FirstOrDefaultAsync();

        if (existingUser != null)
        {
            if (existingUser.Role != "Admin")
            {
                throw new InvalidOperationException(
                    "The Initial Admin email already belongs to a non-Admin user.");
            }

            // Never overwrite an existing Admin account.
            logger.LogInformation(
                "Initial Admin already exists. Seeding skipped.");

            return;
        }

        // Create the initial Admin account.
        var admin = new User
        {
            Id = ObjectId.GenerateNewId().ToString(),
            Name = name,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Role = "Admin",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            // Save the Admin in the existing Users collection.
            await users.InsertOneAsync(admin);

            logger.LogInformation(
                "Initial Admin account created successfully.");
        }
        catch (MongoWriteException ex)
            when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            // Handle another application instance creating the same Admin.
            var duplicateUser = await users
                .Find(user => user.Email == email)
                .FirstOrDefaultAsync();

            if (duplicateUser?.Role == "Admin")
            {
                logger.LogInformation("Initial Admin already exists. Seeding skipped.");
                return;
            }

            throw new InvalidOperationException("Could not create the initial Admin because the email already exists.", ex);
        }
    }
}