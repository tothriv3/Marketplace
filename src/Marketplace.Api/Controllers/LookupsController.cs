using Marketplace.Api.Services;
using Marketplace.Shared.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

/// <summary>Справочники для выпадающих списков клиента.</summary>
[ApiController]
[Route("api/lookups")]
public class LookupsController : ControllerBase
{
    private readonly IOrderService _orders;
    public LookupsController(IOrderService orders) => _orders = orders;

    [HttpGet("order-statuses")]
    public Task<List<LookupDto>> Statuses() => _orders.GetStatusesAsync();

    [HttpGet("delivery-methods")]
    public Task<List<LookupDto>> DeliveryMethods() => _orders.GetDeliveryMethodsAsync();
}
