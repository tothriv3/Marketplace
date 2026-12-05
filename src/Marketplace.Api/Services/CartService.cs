using Marketplace.Api.Data;
using Marketplace.Api.Infrastructure;
using Marketplace.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Services;

public interface ICartService
{
    Task<CartDto> GetAsync(int userId);
    Task<CartDto> AddAsync(int userId, int productId, int quantity);
    Task<CartDto> UpdateQuantityAsync(int userId, int productId, int quantity);
    Task<CartDto> RemoveAsync(int userId, int productId);
}

public class CartService : ICartService
{
    private readonly MarketplaceDbContext _db;

    public CartService(MarketplaceDbContext db) => _db = db;

    public async Task<CartDto> GetAsync(int userId)
    {
        var items = await _db.CartItems.AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.AddedAt)
            .Select(c => new CartItemDto
            {
                ProductId = c.ProductId,
                ProductName = c.Product.Name,
                ImagePath = c.Product.ImagePath,
                UnitPrice = c.Product.Price,      // в корзине — актуальная цена
                Quantity = c.Quantity,
                StockQuantity = c.Product.StockQuantity,
                IsAvailable = c.Product.IsAvailable
            })
            .ToListAsync();

        return new CartDto { Items = items, TotalAmount = items.Sum(i => i.LineTotal) };
    }

    public async Task<CartDto> AddAsync(int userId, int productId, int quantity)
    {
        if (quantity <= 0)
            throw ApiException.BadRequest("Количество должно быть больше нуля.");

        var product = await GetBuyableProductAsync(productId);
        var item = await _db.CartItems.FindAsync(userId, productId);
        var newQuantity = (item?.Quantity ?? 0) + quantity;

        if (newQuantity > product.StockQuantity)
            throw ApiException.Conflict($"На складе только {product.StockQuantity} шт. товара «{product.Name}».");

        if (item is null)
            _db.CartItems.Add(new CartItem { UserId = userId, ProductId = productId, Quantity = newQuantity, AddedAt = DateTime.Now });
        else
            item.Quantity = newQuantity;

        await _db.SaveChangesAsync();
        return await GetAsync(userId);
    }

    public async Task<CartDto> UpdateQuantityAsync(int userId, int productId, int quantity)
    {
        if (quantity <= 0)
            throw ApiException.BadRequest("Количество должно быть больше нуля. Чтобы убрать товар — удалите его.");

        var item = await _db.CartItems.Include(c => c.Product).FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId)
                   ?? throw ApiException.NotFound("Товара нет в корзине.");

        if (quantity > item.Product.StockQuantity)
            throw ApiException.Conflict($"На складе только {item.Product.StockQuantity} шт.");

        item.Quantity = quantity;
        await _db.SaveChangesAsync();
        return await GetAsync(userId);
    }

    public async Task<CartDto> RemoveAsync(int userId, int productId)
    {
        var item = await _db.CartItems.FindAsync(userId, productId);
        if (item is not null)
        {
            _db.CartItems.Remove(item);
            await _db.SaveChangesAsync();
        }
        return await GetAsync(userId);
    }

    private async Task<Product> GetBuyableProductAsync(int productId)
    {
        var product = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId)
                      ?? throw ApiException.NotFound("Товар не найден.");
        if (!product.IsAvailable)
            throw ApiException.Conflict("Товар недоступен для покупки.");
        if (product.StockQuantity <= 0)
            throw ApiException.Conflict("Товара нет на складе.");
        return product;
    }
}
