using Marketplace.Api.Data;
using Marketplace.Api.Infrastructure;
using Marketplace.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Services;

public interface ICatalogService
{
    Task<List<ProductDto>> GetProductsAsync(string? search, int? categoryId, decimal? minPrice,
        decimal? maxPrice, bool onlyAvailable, string? sort);
    Task<ProductDto> GetProductAsync(int id);
    Task<ProductDto> CreateProductAsync(ProductSaveRequest request);
    Task<ProductDto> UpdateProductAsync(int id, ProductSaveRequest request);
    Task<ProductDto> SetStockAsync(int id, int stockQuantity);
    Task<ProductDto> SetAvailabilityAsync(int id, bool isAvailable);

    Task<List<CategoryDto>> GetCategoriesAsync();
    Task<CategoryDto> CreateCategoryAsync(CategorySaveRequest request);
    Task<CategoryDto> UpdateCategoryAsync(int id, CategorySaveRequest request);
}

public class CatalogService : ICatalogService
{
    private readonly MarketplaceDbContext _db;

    public CatalogService(MarketplaceDbContext db) => _db = db;

    // ----------------------------- Товары -----------------------------

    public async Task<List<ProductDto>> GetProductsAsync(string? search, int? categoryId, decimal? minPrice,
        decimal? maxPrice, bool onlyAvailable, string? sort)
    {
        var query = _db.Products.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            query = query.Where(p => p.Name.Contains(text));
        }
        if (categoryId is > 0)
            query = query.Where(p => p.CategoryId == categoryId);
        if (minPrice.HasValue)
            query = query.Where(p => p.Price >= minPrice.Value);
        if (maxPrice.HasValue)
            query = query.Where(p => p.Price <= maxPrice.Value);
        if (onlyAvailable)
            query = query.Where(p => p.IsAvailable && p.StockQuantity > 0);

        query = sort switch
        {
            "price_asc" => query.OrderBy(p => p.Price),
            "price_desc" => query.OrderByDescending(p => p.Price),
            "rating" => query.OrderByDescending(p => p.Reviews.Average(r => (double?)r.Rating) ?? 0)
                             .ThenByDescending(p => p.Reviews.Count),
            _ => query.OrderBy(p => p.Name)
        };

        return await query.Select(Mapping.ToProductDto).ToListAsync();
    }

    public async Task<ProductDto> GetProductAsync(int id) =>
        await _db.Products.AsNoTracking().Where(p => p.Id == id).Select(Mapping.ToProductDto).FirstOrDefaultAsync()
        ?? throw ApiException.NotFound("Товар не найден.");

    public async Task<ProductDto> CreateProductAsync(ProductSaveRequest request)
    {
        await ValidateProductAsync(request);

        var product = new Product { CreatedAt = DateTime.Now };
        Apply(product, request);
        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        return await GetProductAsync(product.Id);
    }

    public async Task<ProductDto> UpdateProductAsync(int id, ProductSaveRequest request)
    {
        await ValidateProductAsync(request);

        var product = await FindProductAsync(id);
        Apply(product, request);
        await _db.SaveChangesAsync();

        // Старые заказы не меняются: цена в них хранится в OrderItems.UnitPrice
        return await GetProductAsync(id);
    }

    public async Task<ProductDto> SetStockAsync(int id, int stockQuantity)
    {
        if (stockQuantity < 0)
            throw ApiException.BadRequest("Количество на складе не может быть отрицательным.");

        var product = await FindProductAsync(id);
        product.StockQuantity = stockQuantity;
        await _db.SaveChangesAsync();
        return await GetProductAsync(id);
    }

    public async Task<ProductDto> SetAvailabilityAsync(int id, bool isAvailable)
    {
        var product = await FindProductAsync(id);
        product.IsAvailable = isAvailable;
        await _db.SaveChangesAsync();
        return await GetProductAsync(id);
    }

    private async Task<Product> FindProductAsync(int id) =>
        await _db.Products.FindAsync(id) ?? throw ApiException.NotFound("Товар не найден.");

    private async Task ValidateProductAsync(ProductSaveRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.Name))
            throw ApiException.BadRequest("Укажите название товара.");
        if (r.Price < 0)
            throw ApiException.BadRequest("Цена не может быть отрицательной.");
        if (r.StockQuantity < 0)
            throw ApiException.BadRequest("Количество на складе не может быть отрицательным.");
        if (r.PackQuantity is <= 0)
            throw ApiException.BadRequest("Количество в упаковке должно быть больше нуля или пустым.");
        if (!await _db.Categories.AnyAsync(c => c.Id == r.CategoryId))
            throw ApiException.BadRequest("Выбранная категория не существует.");
    }

    private static void Apply(Product p, ProductSaveRequest r)
    {
        p.Name = r.Name.Trim();
        p.Description = r.Description?.Trim();
        p.Price = r.Price;
        p.CategoryId = r.CategoryId;
        p.ImagePath = string.IsNullOrWhiteSpace(r.ImagePath) ? null : r.ImagePath.Trim();
        p.StockQuantity = r.StockQuantity;
        p.PackQuantity = r.PackQuantity;
        p.IsAvailable = r.IsAvailable;
    }

    // ---------------------------- Категории ----------------------------

    public async Task<List<CategoryDto>> GetCategoriesAsync() =>
        (await _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync())
        .Select(c => c.ToDto()).ToList();

    public async Task<CategoryDto> CreateCategoryAsync(CategorySaveRequest request)
    {
        var name = await ValidateCategoryAsync(request, null);
        var category = new Category { Name = name, Description = request.Description?.Trim() };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();
        return category.ToDto();
    }

    public async Task<CategoryDto> UpdateCategoryAsync(int id, CategorySaveRequest request)
    {
        var category = await _db.Categories.FindAsync(id) ?? throw ApiException.NotFound("Категория не найдена.");
        category.Name = await ValidateCategoryAsync(request, id);
        category.Description = request.Description?.Trim();
        await _db.SaveChangesAsync();
        return category.ToDto();
    }

    private async Task<string> ValidateCategoryAsync(CategorySaveRequest request, int? currentId)
    {
        var name = request.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw ApiException.BadRequest("Укажите название категории.");
        if (await _db.Categories.AnyAsync(c => c.Name == name && c.Id != currentId))
            throw ApiException.Conflict("Категория с таким названием уже есть.");
        return name;
    }
}
