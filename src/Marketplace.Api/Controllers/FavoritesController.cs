using Marketplace.Api.Infrastructure;
using Marketplace.Api.Services;
using Marketplace.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

/// <summary>Избранное текущего пользователя.</summary>
[ApiController]
[Route("api/favorites")]
[Authorize]
public class FavoritesController : ControllerBase
{
    private readonly IFavoriteService _favorites;
    public FavoritesController(IFavoriteService favorites) => _favorites = favorites;

    [HttpGet]
    public Task<List<ProductDto>> Get() => _favorites.GetAsync(User.GetUserId());

    [HttpPost("{productId:int}")]
    public async Task<IActionResult> Add(int productId)
    {
        await _favorites.AddAsync(User.GetUserId(), productId);
        return NoContent();
    }

    [HttpDelete("{productId:int}")]
    public async Task<IActionResult> Remove(int productId)
    {
        await _favorites.RemoveAsync(User.GetUserId(), productId);
        return NoContent();
    }

    [HttpPost("{productId:int}/move-to-cart")]
    public async Task<IActionResult> MoveToCart(int productId)
    {
        await _favorites.MoveToCartAsync(User.GetUserId(), productId);
        return NoContent();
    }
}
