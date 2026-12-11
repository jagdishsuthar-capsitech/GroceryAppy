
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using GroceryAppy.DTOs.Auth;
using GroceryAppy.Models;
using GroceryAppy.Services.Interfaces;
using GroceryAppy.Settings;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Driver;

namespace GroceryAppy.Services;

public class AuthService : IAuthService
{
    private readonly IMongoCollection<User> _users;
    private readonly JwtSettings _jwtSettings;

    private static readonly HashSet<string> AllowedRoles =
        new(StringComparer.Ordinal)
        {
            "Admin",
            "StoreOwner"
        };

    public AuthService(
        IMongoCollection<User> users,
        IOptions<JwtSettings> jwtOptions)
    {
        _users = users;
        _jwtSettings = jwtOptions.Value;

        ValidateJwtSettings();
    }

    private void ValidateJwtSettings()
    {
        if (string.IsNullOrWhiteSpace(_jwtSettings.SecretKey))
            throw new InvalidOperationException(
                "JWT SecretKey is missing.");

        if (Encoding.UTF8.GetByteCount(_jwtSettings.SecretKey) < 32)
            throw new InvalidOperationException(
                "JWT SecretKey must contain at least 32 bytes.");

        if (string.IsNullOrWhiteSpace(_jwtSettings.Issuer))
            throw new InvalidOperationException(
                "JWT Issuer is missing.");

        if (string.IsNullOrWhiteSpace(_jwtSettings.Audience))
            throw new InvalidOperationException(
                "JWT Audience is missing.");

        if (_jwtSettings.ExpirationInMinutes <= 0)
            throw new InvalidOperationException(
                "JWT expiration must be greater than zero.");
    }

    public async Task<LoginResponseDto?> LoginAsync(LoginDto loginDto)
    {
        if (loginDto == null ||
            string.IsNullOrWhiteSpace(loginDto.Email) ||
            string.IsNullOrWhiteSpace(loginDto.Password))
        {
            return null;
        }

        string email = loginDto.Email.Trim().ToLowerInvariant();

        var user = await _users
            .Find(u => u.Email == email)
            .FirstOrDefaultAsync();

        if (user == null || !user.IsActive)
            return null;

        if (string.IsNullOrWhiteSpace(user.Id) ||
            string.IsNullOrWhiteSpace(user.Name) ||
            string.IsNullOrWhiteSpace(user.Email) ||
            string.IsNullOrWhiteSpace(user.PasswordHash) ||
            string.IsNullOrWhiteSpace(user.Role))
        {
            return null;
        }

        if (!AllowedRoles.Contains(user.Role))
            return null;

        bool passwordValid;

        try
        {
            passwordValid = BCrypt.Net.BCrypt.Verify(
                loginDto.Password,
                user.PasswordHash);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            return null;
        }
        catch (ArgumentException)
        {
            return null;
        }

        if (!passwordValid)
            return null;

        DateTime now = DateTime.UtcNow;

        DateTime expiration = now.AddMinutes(
            _jwtSettings.ExpirationInMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.Name),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.Role, user.Role),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var securityKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));

        var credentials = new SigningCredentials(
            securityKey,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            notBefore: now,
            expires: expiration,
            signingCredentials: credentials);

        string tokenString =
            new JwtSecurityTokenHandler().WriteToken(token);

        return new LoginResponseDto
        {
            Token = tokenString,
            UserId = user.Id,
            Name = user.Name,
            Email = user.Email,
            Role = user.Role,
            ExpiresAt = expiration
        };
    }
}