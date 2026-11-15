using Infrastructure.Entities;
using Microsoft.AspNetCore.Identity;

namespace Api.Services;

public class PasswordService
{
    private readonly PasswordHasher<User> _hasher = new();

    public string HashPassword(User user, string password)
    {
        return _hasher.HashPassword(user, password);
    }

    public bool VerifyPassword(User user, string password)
    {
        try
        {
            var result = _hasher.VerifyHashedPassword(
                user, user.PasswordHash, password);

            return result != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}