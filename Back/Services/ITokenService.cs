using Back.Models;

namespace Back.Services;

public interface ITokenService
{
    string CreateToken(User user);
}