
using System.Security.Claims;
using GroceryAppy.DTOs.Stores;
using GroceryAppy.Models;
using GroceryAppy.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;

namespace GroceryAppy.Controllers;

// Handles store APIs with ownership protection.
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class StoreController : ControllerBase
{
    private readonly IStoreService _storeService;

    // Inject StoreService through its interface.
    public StoreController(IStoreService storeService)
    {
        _storeService = storeService;
    }

    // Get the authenticated user's ID from JWT.
    private string? GetCurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    // Check whether the authenticated user is Admin.
    private bool IsAdmin()
    {
        return User.IsInRole("Admin");
    }

    // GET: api/store?pageNumber=1&pageSize=10
    // Admin can view all active stores.
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<PagedApiResponse<StoreResponseDto>>>> GetAll(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10)
    {
        if (pageNumber < 1 || pageSize < 1 || pageSize > 100)
        {
            return BadRequest(new ApiResponse<object?>
            {
                Status = false,
                Message = "Invalid pagination values.",
                HttpStatusCode = StatusCodes.Status400BadRequest
            });
        }

        var result = await _storeService.GetPagedAsync(
            pageNumber, pageSize);

        return Ok(new ApiResponse<PagedApiResponse<StoreResponseDto>>
        {
            Status = true,
            Message = "Stores retrieved successfully.",
            Result = result,
            HttpStatusCode = StatusCodes.Status200OK
        });
    }

    // GET: api/store/my-stores
    // StoreOwner can retrieve only their own stores.
    [HttpGet("my-stores")]
    [Authorize(Roles = "StoreOwner")]
    public async Task<ActionResult<ApiResponse<List<StoreResponseDto>>>> GetMyStores()
    {
        var ownerId = GetCurrentUserId();

        if (!ObjectId.TryParse(ownerId, out _))
        {
            return Unauthorized(new ApiResponse<List<StoreResponseDto>>
            {
                Status = false,
                Message = "Invalid authenticated user.",
                HttpStatusCode = StatusCodes.Status401Unauthorized
            });
        }

        var stores = await _storeService.GetByOwnerIdAsync(ownerId!);

        return Ok(new ApiResponse<List<StoreResponseDto>>
        {
            Status = true,
            Message = "Your stores retrieved successfully.",
            Result = stores,
            HttpStatusCode = StatusCodes.Status200OK
        });
    }

    // GET: api/store/{id}
    // Admin can view any store; StoreOwner can view their own.
    [HttpGet("{id}")]
    [Authorize(Roles = "Admin,StoreOwner")]
    public async Task<ActionResult<ApiResponse<StoreResponseDto>>> GetById(
        string id)
    {
        if (!ObjectId.TryParse(id, out _))
        {
            return BadRequest(new ApiResponse<StoreResponseDto>
            {
                Status = false,
                Message = "Invalid store ID.",
                HttpStatusCode = StatusCodes.Status400BadRequest
            });
        }

        string? ownerId = IsAdmin() ? null : GetCurrentUserId();

        if (!IsAdmin() && string.IsNullOrWhiteSpace(ownerId))
            return Forbid();

        var store = await _storeService.GetByIdAsync(id, ownerId);

        if (store == null)
        {
            return NotFound(new ApiResponse<StoreResponseDto>
            {
                Status = false,
                Message = "Store not found or access denied.",
                HttpStatusCode = StatusCodes.Status404NotFound
            });
        }

        return Ok(new ApiResponse<StoreResponseDto>
        {
            Status = true,
            Message = "Store retrieved successfully.",
            Result = store,
            HttpStatusCode = StatusCodes.Status200OK
        });
    }

    // GET: api/store/owner/{ownerId}
    // Admin can view stores belonging to any StoreOwner.
    [HttpGet("owner/{ownerId}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<List<StoreResponseDto>>>> GetByOwnerId(
        string ownerId)
    {
        if (!ObjectId.TryParse(ownerId, out _))
        {
            return BadRequest(new ApiResponse<List<StoreResponseDto>>
            {
                Status = false,
                Message = "Invalid owner ID.",
                HttpStatusCode = StatusCodes.Status400BadRequest
            });
        }

        var stores = await _storeService.GetByOwnerIdAsync(ownerId);

        return Ok(new ApiResponse<List<StoreResponseDto>>
        {
            Status = true,
            Message = "Stores retrieved successfully.",
            Result = stores,
            HttpStatusCode = StatusCodes.Status200OK
        });
    }

    // GET: api/store/search?name=market
    // Search only stores accessible to the caller.
    [HttpGet("search")]
    [Authorize(Roles = "Admin,StoreOwner")]
    public async Task<ActionResult<ApiResponse<List<StoreResponseDto>>>> SearchByName(
        [FromQuery] string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest(new ApiResponse<List<StoreResponseDto>>
            {
                Status = false,
                Message = "Store name is required.",
                HttpStatusCode = StatusCodes.Status400BadRequest
            });
        }

        string? ownerId = IsAdmin() ? null : GetCurrentUserId();

        if (!IsAdmin() && string.IsNullOrWhiteSpace(ownerId))
            return Forbid();

        var stores = await _storeService.SearchByNameAsync(
            name, ownerId);

        return Ok(new ApiResponse<List<StoreResponseDto>>
        {
            Status = true,
            Message = "Stores retrieved successfully.",
            Result = stores,
            HttpStatusCode = StatusCodes.Status200OK
        });
    }

    // POST: api/store?ownerId={ownerId}
    // Only Admin can create and assign stores.
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<StoreResponseDto>>> Create(
        [FromBody] CreateStoreDto? storeDto,
        [FromQuery] string? ownerId)
    {
        if (storeDto == null)
        {
            return BadRequest(new ApiResponse<StoreResponseDto>
            {
                Status = false,
                Message = "Store details are required.",
                HttpStatusCode = StatusCodes.Status400BadRequest
            });
        }

        if (!ObjectId.TryParse(ownerId, out _))
        {
            return BadRequest(new ApiResponse<StoreResponseDto>
            {
                Status = false,
                Message = "A valid StoreOwner ID is required.",
                HttpStatusCode = StatusCodes.Status400BadRequest
            });
        }

        try
        {
            var store = await _storeService.CreateAsync(
                storeDto, ownerId!);

            var response = new ApiResponse<StoreResponseDto>
            {
                Status = true,
                Message = "Store created successfully.",
                Result = store,
                HttpStatusCode = StatusCodes.Status201Created
            };

            return CreatedAtAction(
                nameof(GetById),
                new { id = store.Id },
                response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ApiResponse<StoreResponseDto>
            {
                Status = false,
                Message = ex.Message,
                HttpStatusCode = StatusCodes.Status400BadRequest
            });
        }
    }

    // PUT: api/store/{id}
    // StoreOwner can update only their own store.
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin,StoreOwner")]
    public async Task<ActionResult<ApiResponse<object?>>> Update(
        string id,
        [FromBody] UpdateStoreDto? storeDto)
    {
        if (!ObjectId.TryParse(id, out _))
        {
            return BadRequest(new ApiResponse<object?>
            {
                Status = false,
                Message = "Invalid store ID.",
                HttpStatusCode = StatusCodes.Status400BadRequest
            });
        }

        if (storeDto == null)
        {
            return BadRequest(new ApiResponse<object?>
            {
                Status = false,
                Message = "Store details are required.",
                HttpStatusCode = StatusCodes.Status400BadRequest
            });
        }

        string? ownerId = IsAdmin() ? null : GetCurrentUserId();

        if (!IsAdmin() && string.IsNullOrWhiteSpace(ownerId))
            return Forbid();

        try
        {
            var result = await _storeService.UpdateAsync(
                id, storeDto, ownerId);

            if (!result)
            {
                return NotFound(new ApiResponse<object?>
                {
                    Status = false,
                    Message = "Store not found or access denied.",
                    HttpStatusCode = StatusCodes.Status404NotFound
                });
            }

            return Ok(new ApiResponse<object?>
            {
                Status = true,
                Message = "Store updated successfully.",
                HttpStatusCode = StatusCodes.Status200OK
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ApiResponse<object?>
            {
                Status = false,
                Message = ex.Message,
                HttpStatusCode = StatusCodes.Status400BadRequest
            });
        }
    }

    // DELETE: api/store/{id}
    // Only Admin can deactivate stores.
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<object?>>> Deactivate(
        string id)
    {
        if (!ObjectId.TryParse(id, out _))
        {
            return BadRequest(new ApiResponse<object?>
            {
                Status = false,
                Message = "Invalid store ID.",
                HttpStatusCode = StatusCodes.Status400BadRequest
            });
        }

        var result = await _storeService.DeactivateAsync(id);

        if (!result)
        {
            return NotFound(new ApiResponse<object?>
            {
                Status = false,
                Message = "Store not found or already inactive.",
                HttpStatusCode = StatusCodes.Status404NotFound
            });
        }

        return Ok(new ApiResponse<object?>
        {
            Status = true,
            Message = "Store deactivated successfully.",
            HttpStatusCode = StatusCodes.Status200OK
        });
    }
}
