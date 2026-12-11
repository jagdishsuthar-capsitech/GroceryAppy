using GroceryAppy.DTOs.Auth;
using GroceryAppy.Models;
using GroceryAppy.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace GroceryAppy.Controllers;

// Handles user authentication.
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    // Inject the authentication service.
    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    // POST: api/auth/login
    // Allow users to log in without an existing JWT.
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<ApiResponse<LoginResponseDto>>> Login(
        [FromBody] LoginDto loginDto)
    {
        // Authenticate the user and generate a JWT.
        var result = await _authService.LoginAsync(loginDto);

        if (result == null)
        {
            return Unauthorized(new ApiResponse<LoginResponseDto>
            {
                Status = false,
                Message = "Invalid email or password.",
                HttpStatusCode = StatusCodes.Status401Unauthorized
            });
        }

        // Return the authentication token and basic user information.
        return Ok(new ApiResponse<LoginResponseDto>
        {
            Status = true,
            Message = "Login successful.",
            Result = result,
            HttpStatusCode = StatusCodes.Status200OK
        });
    }
}
