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
}
