using Infrastructure;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Api.Services;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace Api.Controllers;

[ApiController]
[Route("api/auth")]

public class AuthController(
    AppDataConnection db,
    PasswordService passwordService,
    JwtService jwtService) : ControllerBase
{
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var user = await db.Users
            .FirstOrDefaultAsync(u => u.Email == request.Email);

        if (user == null ||
            !passwordService.VerifyPassword(user, request.Password))
        {
            return Unauthorized(new { message = "Invalid email or password." });
        }

        var token = jwtService.GenerateToken(user);

        return Ok(new
        {
            token,
            user = new
            {
                user.Id,
                user.Email,
                user.FullName,
                user.Role,
                user.MustChangePassword

            }
        });
    }
    
    [Authorize]
    [HttpGet("me")]
    public IActionResult GetCurrentUser()
    {
        return Ok(new
        {
            id = User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier
            )?.Value,
            role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value
        });
    }
    // POST api/auth/change-password
    // The user proves who they are with the current password and chooses a new one
    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        if (!Guid.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId))
            return Unauthorized();

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
            return Unauthorized();

        if (!passwordService.VerifyPassword(user, request.CurrentPassword))
            return Problem(title: "Wrong password.", detail: "Your current password is not correct.", statusCode: 400);

        if (request.NewPassword.Length < 12)
            return Problem(title: "Password too short.", detail: "The new password must have at least 12 characters.", statusCode: 400);

        if (request.NewPassword == request.CurrentPassword)
            return Problem(title: "Same password.", detail: "The new password must be different from the current one.", statusCode: 400);

        user.PasswordHash = passwordService.HashPassword(user, request.NewPassword);
        user.MustChangePassword = false;

        // Only these two columns change
        await db.Users
            .Where(u => u.Id == user.Id)
            .Set(u => u.PasswordHash, user.PasswordHash)
            .Set(u => u.MustChangePassword, false)
            .UpdateAsync();

        // A new token without the "must change password" marker
        return Ok(new { token = jwtService.GenerateToken(user) });
    }

}

public record LoginRequest(string Email, string Password);
public record ChangePasswordRequest(string CurrentPassword, string NewPassword);