using Back.DTOs;
using Back.Models;
using Microsoft.EntityFrameworkCore;

namespace Back.Services;

public class AuthService(BusDbContext db, ITokenService tokenService)
{
    public async Task<LoginResponse?> LoginAsync(LoginRequest request)
    {
        var user = await db.Users.SingleOrDefaultAsync(x =>
            x.Email.ToLower() == request.Email.Trim().ToLower());

        if (user is null || !PasswordService.Verify(request.Password, user.PasswordHash))
            return null;

        var token = tokenService.CreateToken(user);
        return new LoginResponse(token, user.Email, user.FullName);
    }

    public async Task<LoginResponse?> RegisterAsync(RegisterRequest request)
    {
        var fullName = request.FullName.Trim();
        var email = request.Email.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(fullName) ||
            string.IsNullOrWhiteSpace(email) ||
            !email.Contains('@') ||
            request.Password.Length < 6)
            return null;

        if (await db.Users.AnyAsync(x => x.Email.ToLower() == email))
            return null;

        var user = new User
        {
            Email = email,
            PasswordHash = PasswordService.Hash(request.Password),
            FullName = fullName,
            Role = "User"
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();

        var token = tokenService.CreateToken(user);
        return new LoginResponse(token, user.Email, user.FullName);
    }
}
