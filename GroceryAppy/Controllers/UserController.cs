
using GroceryAppy.DTOs.Users;
using GroceryAppy.Models;
using GroceryAppy.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace GroceryAppy.Controllers;

// Only Admin users can manage StoreOwner accounts.
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class UserController : ControllerBase
{
    private readonly IUserService _userService;

    // Inject the user service.
    public UserController(IUserService userService)
    {
        _userService = userService;
    }

    // POST: api/user/store-owner
    // Create a new StoreOwner account.
    [HttpPost("store-owner")]
    public async Task<ActionResult<ApiResponse<object?>>> CreateStoreOwner(
        [FromBody] CreateStoreOwnerDto dto)
    {
        try
        {
            // Create StoreOwner using the service.
            var result = await _userService.CreateStoreOwnerAsync(dto);

            if (!result)
            {
                return BadRequest(new ApiResponse<object?>
                {
                    Status = false,
                    Message = "StoreOwner creation failed.",
                    HttpStatusCode = StatusCodes.Status400BadRequest
                });
            }

            // Return HTTP 201 when the account is created.
            return StatusCode(StatusCodes.Status201Created,
                new ApiResponse<object?>
                {
                    Status = true,
                    Message = "StoreOwner created successfully.",
                    HttpStatusCode = StatusCodes.Status201Created
                });
        }
        catch (ArgumentException ex)
        {
            // Return validation errors.
            return BadRequest(new ApiResponse<object?>
            {
                Status = false,
                Message = ex.Message,
                HttpStatusCode = StatusCodes.Status400BadRequest
            });
        }
        catch (InvalidOperationException ex)
        {
            // Return conflict when the email already exists.
            return Conflict(new ApiResponse<object?>
            {
                Status = false,
                Message = ex.Message,
                HttpStatusCode = StatusCodes.Status409Conflict
            });
        }
    }
}
