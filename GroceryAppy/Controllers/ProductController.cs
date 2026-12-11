using GroceryAppy.DTOs.Products;
using GroceryAppy.Models;
using GroceryAppy.Services;
using GroceryAppy.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;


namespace GroceryAppy.Controllers;

// Only Admin and StoreOwner can access product operations.
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,StoreOwner")]
public class ProductController : ControllerBase
{
    private readonly IProductService _productService;

    // Inject ProductService.
    public ProductController(IProductService productService)
    {
        _productService = productService;
    }

    // GET: api/product?pageNumber=1&pageSize=10
    // Get active products with pagination.
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedApiResponse<ProductResponseDto>>>> GetAll(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10)
    {
        // Validate pagination values.
        if (pageNumber < 1 || pageSize < 1 || pageSize > 100)
        {
            return BadRequest(new ApiResponse<object?>
            {
                Status = false,
                Message = "Page number must be positive and page size must be between 1 and 100.",
                HttpStatusCode = StatusCodes.Status400BadRequest
            });
        }

        try
        {
            // Retrieve paginated products.
            var result = await _productService.GetPagedAsync(
                pageNumber, pageSize);

            return Ok(new ApiResponse<PagedApiResponse<ProductResponseDto>>
            {
                Status = true,
                Message = "Products retrieved successfully.",
                Result = result,
                HttpStatusCode = StatusCodes.Status200OK
            });
        }
        catch (ArgumentOutOfRangeException)
        {
            // Handle page numbers that exceed supported limits.
            return BadRequest(new ApiResponse<object?>
            {
                Status = false,
                Message = "Requested page number is too large.",
                HttpStatusCode = StatusCodes.Status400BadRequest
            });
        }
    }

    // GET: api/product/{id}
    // Get one active product.
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<ProductResponseDto>>> GetById(
        string id)
    {
        // Validate MongoDB ObjectId.
        if (!ObjectId.TryParse(id, out _))
        {
            return BadRequest(new ApiResponse<ProductResponseDto>
            {
                Status = false,
                Message = "Invalid Product ID.",
                HttpStatusCode = StatusCodes.Status400BadRequest
            });
        }

        var product = await _productService.GetByIdAsync(id);

        if (product == null)
        {
            return NotFound(new ApiResponse<ProductResponseDto>
            {
                Status = false,
                Message = "Product not found.",
                HttpStatusCode = StatusCodes.Status404NotFound
            });
        }

        return Ok(new ApiResponse<ProductResponseDto>
        {
            Status = true,
            Message = "Product retrieved successfully.",
            Result = product,
            HttpStatusCode = StatusCodes.Status200OK
        });
    }

    // GET: api/product/search?name=apple
    // Search active products by name.
    [HttpGet("search")]
    public async Task<ActionResult<ApiResponse<List<ProductResponseDto>>>> SearchByName(
        [FromQuery] string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest(new ApiResponse<List<ProductResponseDto>>
            {
                Status = false,
                Message = "Product name is required.",
                HttpStatusCode = StatusCodes.Status400BadRequest
            });
        }

        var products = await _productService.SearchByNameAsync(name);

        return Ok(new ApiResponse<List<ProductResponseDto>>
        {
            Status = true,
            Message = "Products retrieved successfully.",
            Result = products,
            HttpStatusCode = StatusCodes.Status200OK
        });
    }

    // POST: api/product
    // Only Admin can create global products.
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<ProductResponseDto>>> Create(
        [FromBody] CreateProductDto productDto)
    {
        try
        {
            var product = await _productService.CreateAsync(productDto);

            var response = new ApiResponse<ProductResponseDto>
            {
                Status = true,
                Message = "Product created successfully.",
                Result = product,
                HttpStatusCode = StatusCodes.Status201Created
            };

            // Return the location of the newly created product.
            return CreatedAtAction(
                nameof(GetById),
                new { id = product.Id },
                response);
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

    // PUT: api/product/{id}
    // Only Admin can update global products.
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<object?>>> Update(
        string id,
        [FromBody] UpdateProductDto productDto)
    {
        if (!ObjectId.TryParse(id, out _))
        {
            return BadRequest(new ApiResponse<object?>
            {
                Status = false,
                Message = "Invalid Product ID.",
                HttpStatusCode = StatusCodes.Status400BadRequest
            });
        }

        try
        {
            var result = await _productService.UpdateAsync(id, productDto);

            if (!result)
            {
                return NotFound(new ApiResponse<object?>
                {
                    Status = false,
                    Message = "Product not found or inactive.",
                    HttpStatusCode = StatusCodes.Status404NotFound
                });
            }

            return Ok(new ApiResponse<object?>
            {
                Status = true,
                Message = "Product updated successfully.",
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

    // DELETE: api/product/{id}
    // Soft-delete a product instead of permanently removing it.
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
                Message = "Invalid Product ID.",
                HttpStatusCode = StatusCodes.Status400BadRequest
            });
        }

        var result = await _productService.DeactivateAsync(id);

        if (!result)
        {
            return NotFound(new ApiResponse<object?>
            {
                Status = false,
                Message = "Product not found or already inactive.",
                HttpStatusCode = StatusCodes.Status404NotFound
            });
        }

        return Ok(new ApiResponse<object?>
        {
            Status = true,
            Message = "Product deactivated successfully.",
            HttpStatusCode = StatusCodes.Status200OK
        });
    }
}
