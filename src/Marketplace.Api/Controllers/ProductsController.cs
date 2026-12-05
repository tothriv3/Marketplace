using Marketplace.Api.Infrastructure;
using Marketplace.Api.Services;
using Marketplace.Shared;
using Marketplace.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

/// <summary>Каталог: смотреть может гость, менять — только админ.</summary>
[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    private readonly ICatalogService _catalog;
    private readonly IReviewService _reviews;

    public ProductsController(ICatalogService catalog, IReviewService reviews)
    {
        _catalog = catalog;
        _reviews = reviews;
    }

    /// <summary>Поиск по названию, фильтр по категории и цене, сортировка (name | price_asc | price_desc | rating).</summary>
    [HttpGet]
    public Task<List<ProductDto>> Get([FromQuery] string? search, [FromQuery] int? categoryId,
        [FromQuery] decimal? minPrice, [FromQuery] decimal? maxPrice,
        [FromQuery] bool onlyAvailable = false, [FromQuery] string? sort = null)
        => _catalog.GetProductsAsync(search, categoryId, minPrice, maxPrice, onlyAvailable, sort);

    [HttpGet("{id:int}")]
    public Task<ProductDto> GetById(int id) => _catalog.GetProductAsync(id);

    [HttpPost, Authorize(Roles = RoleNames.Admin)]
    public Task<ProductDto> Create(ProductSaveRequest request) => _catalog.CreateProductAsync(request);

    [HttpPut("{id:int}"), Authorize(Roles = RoleNames.Admin)]
    public Task<ProductDto> Update(int id, ProductSaveRequest request) => _catalog.UpdateProductAsync(id, request);

    [HttpPatch("{id:int}/stock"), Authorize(Roles = RoleNames.Admin)]
    public Task<ProductDto> SetStock(int id, StockUpdateRequest request) => _catalog.SetStockAsync(id, request.StockQuantity);

    [HttpPatch("{id:int}/availability"), Authorize(Roles = RoleNames.Admin)]
    public Task<ProductDto> SetAvailability(int id, AvailabilityUpdateRequest request) =>
        _catalog.SetAvailabilityAsync(id, request.IsAvailable);

    // -------- Отзывы о товаре --------

    [HttpGet("{id:int}/reviews")]
    public Task<List<ReviewDto>> GetReviews(int id) => _reviews.GetForProductAsync(id);

    [HttpPost("{id:int}/reviews"), Authorize]
    public Task<ReviewDto> AddReview(int id, ReviewCreateRequest request) =>
        _reviews.SaveAsync(User.GetUserId(), id, request);
}
