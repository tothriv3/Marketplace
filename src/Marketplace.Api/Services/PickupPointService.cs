using Marketplace.Api.Data;
using Marketplace.Api.Infrastructure;
using Marketplace.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Services;

public interface IPickupPointService
{
    Task<List<PickupPointDto>> GetAsync(bool includeInactive);
    Task<PickupPointDto> CreateAsync(PickupPointSaveRequest request);
    Task<PickupPointDto> UpdateAsync(int id, PickupPointSaveRequest request);
}

public class PickupPointService : IPickupPointService
{
    private readonly MarketplaceDbContext _db;

    public PickupPointService(MarketplaceDbContext db) => _db = db;

    public async Task<List<PickupPointDto>> GetAsync(bool includeInactive)
    {
        var query = _db.PickupPoints.AsNoTracking();
        if (!includeInactive)
            query = query.Where(p => p.IsActive);
        return (await query.OrderBy(p => p.Name).ToListAsync()).Select(p => p.ToDto()).ToList();
    }

    public async Task<PickupPointDto> CreateAsync(PickupPointSaveRequest request)
    {
        Validate(request);
        var point = new PickupPoint();
        Apply(point, request);
        _db.PickupPoints.Add(point);
        await _db.SaveChangesAsync();
        return point.ToDto();
    }

    /// <summary>
    /// ПВЗ не удаляем (на него ссылаются старые заказы) — вместо удаления выключаем IsActive.
    /// </summary>
    public async Task<PickupPointDto> UpdateAsync(int id, PickupPointSaveRequest request)
    {
        Validate(request);
        var point = await _db.PickupPoints.FindAsync(id) ?? throw ApiException.NotFound("ПВЗ не найден.");
        Apply(point, request);
        await _db.SaveChangesAsync();
        return point.ToDto();
    }

    private static void Validate(PickupPointSaveRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.Name)) throw ApiException.BadRequest("Укажите название ПВЗ.");
        if (string.IsNullOrWhiteSpace(r.Address)) throw ApiException.BadRequest("Укажите адрес ПВЗ.");
    }

    private static void Apply(PickupPoint p, PickupPointSaveRequest r)
    {
        p.Name = r.Name.Trim();
        p.Address = r.Address.Trim();
        p.WorkingHours = string.IsNullOrWhiteSpace(r.WorkingHours) ? null : r.WorkingHours.Trim();
        p.IsActive = r.IsActive;
    }
}
