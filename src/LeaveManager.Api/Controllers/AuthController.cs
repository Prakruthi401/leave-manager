using LeaveManager.Data;
using LeaveManager.Dtos;
using LeaveManager.Models;
using LeaveManager.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeaveManager.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly LeaveContext _db;
    private readonly TokenService _tokens;

    public AuthController(LeaveContext db, TokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    /// <summary>Create an employee account.</summary>
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email))
            return Problem(statusCode: 409, title: "Email already registered");

        var user = new AppUser
        {
            Name = req.Name.Trim(),
            Email = email,
            PasswordHash = PasswordHasher.Hash(req.Password),
            Role = Role.Employee
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return Ok(ToResponse(user));
    }

    /// <summary>Log in and receive a JWT.</summary>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user == null || !PasswordHasher.Verify(req.Password, user.PasswordHash))
            return Unauthorized(new { title = "Wrong email or password" });
        return Ok(ToResponse(user));
    }

    private AuthResponse ToResponse(AppUser user)
    {
        var (token, expires) = _tokens.Create(user);
        return new AuthResponse(user.Id, token, user.Name, user.Email, user.Role.ToString(), expires);
    }
}
