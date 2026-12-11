using GroceryAppy.DTOs.Users;

namespace GroceryAppy.Services.Interfaces;

public interface IUserService
{
    Task<bool> CreateStoreOwnerAsync(CreateStoreOwnerDto dto);
}