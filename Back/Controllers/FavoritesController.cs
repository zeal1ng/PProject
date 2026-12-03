using System.Security.Claims;
using Back.DTOs;
using Back.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Back.Controllers;

[ApiController]
[Route("api/favorites")]
[Authorize]
public class FavoritesController(FavoriteService service) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> Get() => Ok(await service.GetAsync(UserId));

    [HttpPost]
    public async Task<IActionResult> Add(FavoriteRequest request) =>
        Ok(await service.AddAsync(UserId, request));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id) =>
        await service.DeleteAsync(UserId, id) ? NoContent() : NotFound();
}
