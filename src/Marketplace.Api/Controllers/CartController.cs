using Marketplace.Api.Infrastructure;
using Marketplace.Api.Services;
using Marketplace.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

/// <summary>Корзина текущего пользователя.</summary>
[ApiController]
[Route("api/cart")]
[Authorize]
public class CartController : ControllerBase
{
    private readonly ICartService _cart;
    public CartController(ICartService cart) => _cart = cart;

    [HttpGet]
    public Task<CartDto> Get() => _cart.GetAsync(User.GetUserId());

    [HttpPost]
    public Task<CartDto> Add(CartAddRequest request) =>
        _cart.AddAsync(User.GetUserId(), request.ProductId, request.Quantity);

    [HttpPut("{productId:int}")]
    public Task<CartDto> Update(int productId, CartUpdateRequest request) =>
        _cart.UpdateQuantityAsync(User.GetUserId(), productId, request.Quantity);

    [HttpDelete("{productId:int}")]
    public Task<CartDto> Remove(int productId) => _cart.RemoveAsync(User.GetUserId(), productId);
}
