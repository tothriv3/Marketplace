using Marketplace.Api.Data;
using Marketplace.Api.Infrastructure;
using Marketplace.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Services;

public interface IReviewService
{
    Task<List<ReviewDto>> GetForProductAsync(int productId);
    Task<List<ReviewDto>> GetAllAsync();
    Task<ReviewDto> SaveAsync(int userId, int productId, ReviewCreateRequest request);
    Task DeleteAsync(int reviewId);
}

public class ReviewService : IReviewService
{
    private readonly MarketplaceDbContext _db;

    public ReviewService(MarketplaceDbContext db) => _db = db;

    public Task<List<ReviewDto>> GetForProductAsync(int productId) =>
        _db.Reviews.AsNoTracking()
            .Where(r => r.ProductId == productId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(Mapping.ToReviewDto)
            .ToListAsync();

    /// <summary>Все отзывы — для модерации администратором.</summary>
    public Task<List<ReviewDto>> GetAllAsync() =>
        _db.Reviews.AsNoTracking()
            .OrderByDescending(r => r.CreatedAt)
            .Select(Mapping.ToReviewDto)
            .ToListAsync();

    /// <summary>Один пользователь — один отзыв на товар. Повторная отправка обновляет его.</summary>
    public async Task<ReviewDto> SaveAsync(int userId, int productId, ReviewCreateRequest request)
    {
        if (request.Rating is < 1 or > 5)
            throw ApiException.BadRequest("Оценка должна быть от 1 до 5.");
        if (request.Comment?.Length > 1000)
            throw ApiException.BadRequest("Отзыв не длиннее 1000 символов.");
        if (!await _db.Products.AnyAsync(p => p.Id == productId))
            throw ApiException.NotFound("Товар не найден.");

        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.ProductId == productId && r.UserId == userId);
        if (review is null)
        {
            review = new Review { ProductId = productId, UserId = userId };
            _db.Reviews.Add(review);
        }

        review.Rating = (byte)request.Rating;
        review.Comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();
        review.CreatedAt = DateTime.Now;
        await _db.SaveChangesAsync();

        return await _db.Reviews.AsNoTracking().Where(r => r.Id == review.Id).Select(Mapping.ToReviewDto).FirstAsync();
    }

    public async Task DeleteAsync(int reviewId)
    {
        var review = await _db.Reviews.FindAsync(reviewId) ?? throw ApiException.NotFound("Отзыв не найден.");
        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync();
    }
}
