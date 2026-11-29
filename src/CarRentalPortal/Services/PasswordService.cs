using CarRentalPortal.Models;
using Microsoft.AspNetCore.Identity;

namespace CarRentalPortal.Services;

public interface IPasswordService
{
    string Hash(string password);
    bool Verify(string hash, string password);
}

public class PasswordService : IPasswordService
{
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(new User(), password);

    public bool Verify(string hash, string password)
    {
        var result = _hasher.VerifyHashedPassword(new User(), hash, password);
        return result == PasswordVerificationResult.Success
            || result == PasswordVerificationResult.SuccessRehashNeeded;
    }
}
