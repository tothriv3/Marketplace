using Marketplace.Api.Data;
using Marketplace.Api.Infrastructure;
using Marketplace.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Services;

public interface IFavoriteService
{
    Task<List<ProductDto>> GetAsync(int userId);
    Task AddAsync(int userId, int productId);
    Task RemoveAsync(int userId, int productId);
    Task MoveToCartAsync(int userId, int productId);
}

public class FavoriteService : IFavoriteService
{
    private readonly MarketplaceDbContext _db;
    private readonly ICartService _cart;

    public FavoriteService(MarketplaceDbContext db, ICartService cart)
    {
        _db = db;
        _cart = cart;
    }

    public Task<List<ProductDto>> GetAsync(int userId) =>
        _db.Favorites.AsNoTracking()
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.AddedAt)
            .Select(f => f.Product)
            .Select(Mapping.ToProductDto)
            .ToListAsync();

    public async Task AddAsync(int userId, int productId)
    {
        if (!await _db.Products.AnyAsync(p => p.Id == productId))
            throw ApiException.NotFound("Товар не найден.");

        if (await _db.Favorites.AnyAsync(f => f.UserId == userId && f.ProductId == productId))
            return; // уже в избранном — ничего не делаем

        _db.Favorites.Add(new Favorite { UserId = userId, ProductId = productId, AddedAt = DateTime.Now });
        await _db.SaveChangesAsync();
    }

    public async Task RemoveAsync(int userId, int productId)
    {
        var fav = await _db.Favorites.FindAsync(userId, productId);
        if (fav is null) return;
        _db.Favorites.Remove(fav);
        await _db.SaveChangesAsync();
    }

    /// <summary>Перенести из избранного в корзину (1 шт.) и убрать из избранного.</summary>
    public async Task MoveToCartAsync(int userId, int productId)
    {
        await _cart.AddAsync(userId, productId, 1);
        await RemoveAsync(userId, productId);
    }
}
