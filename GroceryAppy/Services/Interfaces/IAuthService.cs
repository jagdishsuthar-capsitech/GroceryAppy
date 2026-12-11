using GroceryAppy.DTOs.Auth;

namespace GroceryAppy.Services.Interfaces;

public interface IAuthService
{
    Task<LoginResponseDto?> LoginAsync(LoginDto loginDto);
}