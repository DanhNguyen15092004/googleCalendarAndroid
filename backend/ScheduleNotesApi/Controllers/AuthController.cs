using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ScheduleNotesApi.Services;
using System.Security.Claims;
using ScheduleNotesApi.Data.Entities;
using ScheduleNotesApi.Data;
using Microsoft.EntityFrameworkCore;

namespace ScheduleNotesApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IJwtService _jwtService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        ApplicationDbContext context,
        IJwtService jwtService,
        ILogger<AuthController> logger)
    {
        _context = context;
        _jwtService = jwtService;
        _logger = logger;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequestDto dto)
    {
        try
        {
            if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
                return BadRequest(new
                {
                    success = false,
                    errors = new[] { "Email already in use." }
                });

            if (await _context.Users.AnyAsync(u => u.Username == dto.Username))
                return BadRequest(new
                {
                    success = false,
                    errors = new[] { "Username already taken." }
                });

            var user = new User
            {
                Email = dto.Email,
                Username = dto.Username,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                FullName = dto.FullName,
                Timezone = dto.Timezone,
                IsActive = true,
                IsVerified = true
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                message = "User registered successfully",
                data = new
                {
                    userId = user.UserId,
                    email = user.Email,
                    username = user.Username
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error registering user");
            return StatusCode(500, new
            {
                success = false,
                errors = new[] { "An error occurred while registering user" }
            });
        }
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto dto)
    {
        try
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
            if (user == null || !user.IsActive)
            {
                return Unauthorized(new
                {
                    success = false,
                    errors = new[] { "Invalid email or password" }
                });
            }

            if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            {
                return Unauthorized(new
                {
                    success = false,
                    errors = new[] { "Invalid email or password" }
                });
            }

            user.LastLoginAt = DateTime.UtcNow;
            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            var token = _jwtService.GenerateToken(user);

            return Ok(new
            {
                success = true,
                data = new AuthResponseDto
                {
                    UserId = user.UserId,
                    Email = user.Email,
                    Token = token
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during login");
            return StatusCode(500, new
            {
                success = false,
                errors = new[] { "An error occurred during login" }
            });
        }
    }
}