using System.Linq.Expressions;
using Marketplace.Api.Data;
using Marketplace.Shared.Dtos;

namespace Marketplace.Api.Services;

/// <summary>Проекции сущностей в DTO. Выполняются на стороне SQL Server.</summary>
public static class Mapping
{
    /// <summary>Товар + категория + средний рейтинг (считается из Reviews, в таблице не хранится).</summary>
    public static readonly Expression<Func<Product, ProductDto>> ToProductDto = p => new ProductDto
    {
        Id = p.Id,
        Name = p.Name,
        Description = p.Description,
        Price = p.Price,
        CategoryId = p.CategoryId,
        CategoryName = p.Category.Name,
        ImagePath = p.ImagePath,
        StockQuantity = p.StockQuantity,
        PackQuantity = p.PackQuantity,
        IsAvailable = p.IsAvailable,
        AverageRating = p.Reviews.Average(r => (double?)r.Rating) ?? 0,
        ReviewsCount = p.Reviews.Count
    };

    public static readonly Expression<Func<Review, ReviewDto>> ToReviewDto = r => new ReviewDto
    {
        Id = r.Id,
        ProductId = r.ProductId,
        ProductName = r.Product.Name,
        UserId = r.UserId,
        UserLogin = r.User.Login,
        Rating = r.Rating,
        Comment = r.Comment,
        CreatedAt = r.CreatedAt
    };

    public static readonly Expression<Func<Order, OrderSummaryDto>> ToOrderSummary = o => new OrderSummaryDto
    {
        Id = o.Id,
        CreatedAt = o.CreatedAt,
        UserLogin = o.User.Login,
        StatusId = o.StatusId,
        StatusName = o.Status.Name,
        DeliveryMethodId = o.DeliveryMethodId,
        DeliveryMethodName = o.DeliveryMethod.Name,
        DeliveryAddress = o.DeliveryAddress,
        PickupPointName = o.PickupPoint != null ? o.PickupPoint.Name : null,
        PickupPointAddress = o.PickupPoint != null ? o.PickupPoint.Address : null,
        TotalAmount = o.Items.Sum(i => i.UnitPrice * i.Quantity),
        ItemsCount = o.Items.Sum(i => i.Quantity)
    };

    public static PickupPointDto ToDto(this PickupPoint p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        Address = p.Address,
        WorkingHours = p.WorkingHours,
        IsActive = p.IsActive
    };

    public static CategoryDto ToDto(this Category c) => new()
    {
        Id = c.Id,
        Name = c.Name,
        Description = c.Description
    };
}
