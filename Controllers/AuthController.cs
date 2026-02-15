using CalendarApi.Data;
using CalendarApi.Models;
using CalendarApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CalendarApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IFirebaseAuthService _firebaseAuth;

    public AuthController(AppDbContext context, IFirebaseAuthService firebaseAuth)
    {
        _context = context;
        _firebaseAuth = firebaseAuth;
    }

    // POST: api/auth/register
    [HttpPost("register")]
    public async Task<ActionResult<object>> Register([FromBody] RegisterRequest request)
    {
        try
        {
            // Register with Firebase
            var (token, uid, email) = await _firebaseAuth.RegisterAsync(
                request.Email, request.Password, request.FirstName, request.LastName);

            if (token == null || uid == null)
            {
                return BadRequest(new { message = "Firebase registration failed" });
            }

            // Check if user already exists in our database
            if (await _context.Users.AnyAsync(u => u.FirebaseUid == uid))
            {
                return BadRequest(new { message = "User already exists" });
            }

            // Create user in our database
            var user = new User
            {
                FirebaseUid = uid,
                Email = email ?? request.Email,
                FirstName = request.FirstName,
                LastName = request.LastName
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "User registered successfully",
                token = token,
                user = new { id = user.Id, uid = user.FirebaseUid, email = user.Email, firstName = user.FirstName, lastName = user.LastName }
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // POST: api/auth/login
    [HttpPost("login")]
    public async Task<ActionResult<object>> Login([FromBody] LoginRequest request)
    {
        try
        {
            // Login with Firebase
            var (token, uid, email) = await _firebaseAuth.LoginAsync(request.Email, request.Password);

            if (token == null || uid == null)
            {
                return Unauthorized(new { message = "Invalid email or password" });
            }

            // Get user from our database
            var user = await _context.Users.FirstOrDefaultAsync(u => u.FirebaseUid == uid);

            // If user doesn't exist, create a new one (auto-provision)
            if (user == null)
            {
                user = new User
                {
                    FirebaseUid = uid,
                    Email = email ?? request.Email,
                    FirstName = request.FirstName ?? "",
                    LastName = request.LastName ?? ""
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();
            }

            return Ok(new
            {
                message = "Login successful",
                token = token,
                user = new { id = user.Id, uid = user.FirebaseUid, email = user.Email, firstName = user.FirstName, lastName = user.LastName }
            });
        }
        catch (Exception ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }
}

public class RegisterRequest
{
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!;
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
}

public class LoginRequest
{
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
}
