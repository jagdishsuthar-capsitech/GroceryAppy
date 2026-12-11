using System.Security.Claims;
using GroceryAppy.DTOs.Inventory;
using GroceryAppy.Models;
using GroceryAppy.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace GroceryAppy.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,StoreOwner")]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;

    public InventoryController(IInventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    // Get authenticated StoreOwner ID.
    // Admin requests do not need an owner filter.
    private string? GetOwnerId()
    {
        if (User.IsInRole("Admin"))
            return null;

        return User.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    // POST: api/inventory
    [HttpPost]
    public async Task<ActionResult<ApiResponse<InventoryResponseDto>>> Create(
        [FromBody] CreateInventoryDto dto)
    {
        try
        {
            var inventory = await _inventoryService.CreateAsync(
                dto, GetOwnerId());

            var response = new ApiResponse<InventoryResponseDto>
            {
                Status = true,
                Message = "Inventory created successfully.",
                Result = inventory,
                HttpStatusCode = StatusCodes.Status201Created
            };

            return StatusCode(StatusCodes.Status201Created, response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ApiResponse<InventoryResponseDto>
            {
                Status = false,
                Message = ex.Message,
                HttpStatusCode = StatusCodes.Status400BadRequest
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ApiResponse<InventoryResponseDto>
            {
                Status = false,
                Message = ex.Message,
                HttpStatusCode = StatusCodes.Status404NotFound
            });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new ApiResponse<InventoryResponseDto>
            {
                Status = false,
                Message = ex.Message,
                HttpStatusCode = StatusCodes.Status409Conflict
            });
        }
    }

    // GET: api/inventory/{id}
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<InventoryResponseDto>>> GetById(
        string id)
    {
        try
        {
            var inventory = await _inventoryService.GetByIdAsync(
                id, GetOwnerId());

            if (inventory == null)
            {
                return NotFound(new ApiResponse<InventoryResponseDto>
                {
                    Status = false,
                    Message = "Inventory not found.",
                    HttpStatusCode = StatusCodes.Status404NotFound
                });
            }

            return Ok(new ApiResponse<InventoryResponseDto>
            {
                Status = true,
                Message = "Inventory retrieved successfully.",
                Result = inventory,
                HttpStatusCode = StatusCodes.Status200OK
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ApiResponse<InventoryResponseDto>
            {
                Status = false,
                Message = ex.Message,
                HttpStatusCode = StatusCodes.Status400BadRequest
            });
        }
    }

    // GET: api/inventory/store/{storeId}
    [HttpGet("store/{storeId}")]
    public async Task<ActionResult<ApiResponse<List<InventoryResponseDto>>>> GetByStoreId(
        string storeId)
    {
        try
        {
            var inventory = await _inventoryService.GetByStoreIdAsync(
                storeId, GetOwnerId());

            return Ok(new ApiResponse<List<InventoryResponseDto>>
            {
                Status = true,
                Message = "Store inventory retrieved successfully.",
                Result = inventory,
                HttpStatusCode = StatusCodes.Status200OK
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ApiResponse<List<InventoryResponseDto>>
            {
                Status = false,
                Message = ex.Message,
                HttpStatusCode = StatusCodes.Status400BadRequest
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ApiResponse<List<InventoryResponseDto>>
            {
                Status = false,
                Message = ex.Message,
                HttpStatusCode = StatusCodes.Status404NotFound
            });
        }
    }

    // PUT: api/inventory/{id}
    [HttpPut("{id}")]
    public async Task<ActionResult<ApiResponse<object?>>> Update(
        string id,
        [FromBody] UpdateInventoryDto dto)
    {
        try
        {
            var result = await _inventoryService.UpdateAsync(
                id, dto, GetOwnerId());

            if (!result)
            {
                return NotFound(new ApiResponse<object?>
                {
                    Status = false,
                    Message = "Inventory not found.",
                    HttpStatusCode = StatusCodes.Status404NotFound
                });
            }

            return Ok(new ApiResponse<object?>
            {
                Status = true,
                Message = "Inventory updated successfully.",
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

    // DELETE: api/inventory/{id}
    [HttpDelete("{id}")]
    public async Task<ActionResult<ApiResponse<object?>>> Delete(string id)
    {
        try
        {
            var result = await _inventoryService.DeleteAsync(
                id, GetOwnerId());

            if (!result)
            {
                return NotFound(new ApiResponse<object?>
                {
                    Status = false,
                    Message = "Inventory not found.",
                    HttpStatusCode = StatusCodes.Status404NotFound
                });
            }

            return Ok(new ApiResponse<object?>
            {
                Status = true,
                Message = "Inventory removed successfully.",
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
}
