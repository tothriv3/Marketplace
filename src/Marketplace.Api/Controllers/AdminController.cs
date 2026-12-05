using Marketplace.Api.Services;
using Marketplace.Shared;
using Marketplace.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

/// <summary>Панель администратора: заказы и модерация отзывов.</summary>
[ApiController]
[Route("api/admin")]
[Authorize(Roles = RoleNames.Admin)]
public class AdminController : ControllerBase
{
    private readonly IOrderService _orders;
    private readonly IReviewService _reviews;

    public AdminController(IOrderService orders, IReviewService reviews)
    {
        _orders = orders;
        _reviews = reviews;
    }

    [HttpGet("orders")]
    public Task<List<OrderSummaryDto>> GetOrders([FromQuery] int? statusId, [FromQuery] string sort = "newest") =>
        _orders.GetAllOrdersAsync(statusId, sort != "oldest");

    [HttpPatch("orders/{id:int}/status")]
    public Task<OrderDetailsDto> ChangeStatus(int id, OrderStatusUpdateRequest request) =>
        _orders.ChangeStatusAsync(id, request.StatusId);

    [HttpGet("reviews")]
    public Task<List<ReviewDto>> GetReviews() => _reviews.GetAllAsync();

    [HttpDelete("reviews/{id:int}")]
    public async Task<IActionResult> DeleteReview(int id)
    {
        await _reviews.DeleteAsync(id);
        return NoContent();
    }
}
