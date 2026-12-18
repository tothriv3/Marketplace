using Marketplace.Api.Infrastructure;
using Marketplace.Api.Services;
using Marketplace.Shared;
using Marketplace.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

/// <summary>Заказы текущего пользователя.</summary>
[ApiController]
[Route("api/orders")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orders;
    public OrdersController(IOrderService orders) => _orders = orders;

    /// <summary>Оформить всю корзину.</summary>
    [HttpPost("checkout")]
    public Task<OrderDetailsDto> Checkout(CheckoutRequest request) =>
        _orders.CheckoutCartAsync(User.GetUserId(), request);

    /// <summary>Купить один товар сразу, без корзины.</summary>
    [HttpPost("buy-now")]
    public Task<OrderDetailsDto> BuyNow(BuyNowRequest request) =>
        _orders.BuyNowAsync(User.GetUserId(), request);

    /// <summary>История заказов. sort = newest | oldest.</summary>
    [HttpGet]
    public Task<List<OrderSummaryDto>> Get([FromQuery] string sort = "newest") =>
        _orders.GetUserOrdersAsync(User.GetUserId(), sort != "oldest");

    [HttpGet("{id:int}")]
    public Task<OrderDetailsDto> GetById(int id) =>
        _orders.GetOrderAsync(id, User.IsInRole(RoleNames.Admin) ? null : User.GetUserId());

    [HttpPost("{id:int}/cancel")]
    public Task<OrderDetailsDto> Cancel(int id) => _orders.CancelByUserAsync(id, User.GetUserId());
}
