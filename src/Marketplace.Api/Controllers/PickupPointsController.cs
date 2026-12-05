using Marketplace.Api.Services;
using Marketplace.Shared;
using Marketplace.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

[ApiController]
[Route("api/pickup-points")]
public class PickupPointsController : ControllerBase
{
    private readonly IPickupPointService _points;
    public PickupPointsController(IPickupPointService points) => _points = points;

    /// <summary>Активные ПВЗ. Админ может запросить все (?all=true).</summary>
    [HttpGet]
    public Task<List<PickupPointDto>> Get([FromQuery] bool all = false) =>
        _points.GetAsync(all && User.IsInRole(RoleNames.Admin));

    [HttpPost, Authorize(Roles = RoleNames.Admin)]
    public Task<PickupPointDto> Create(PickupPointSaveRequest request) => _points.CreateAsync(request);

    [HttpPut("{id:int}"), Authorize(Roles = RoleNames.Admin)]
    public Task<PickupPointDto> Update(int id, PickupPointSaveRequest request) => _points.UpdateAsync(id, request);
}
