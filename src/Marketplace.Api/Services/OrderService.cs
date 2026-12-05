using Marketplace.Api.Data;
using Marketplace.Api.Infrastructure;
using Marketplace.Shared;
using Marketplace.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Services;

public interface IOrderService
{
    Task<OrderDetailsDto> CheckoutCartAsync(int userId, CheckoutRequest request);
    Task<OrderDetailsDto> BuyNowAsync(int userId, BuyNowRequest request);
    Task<List<OrderSummaryDto>> GetUserOrdersAsync(int userId, bool newestFirst);
    Task<List<OrderSummaryDto>> GetAllOrdersAsync(int? statusId, bool newestFirst);
    Task<OrderDetailsDto> GetOrderAsync(int orderId, int? ownerUserId);
    Task<OrderDetailsDto> ChangeStatusAsync(int orderId, int statusId);
    Task<OrderDetailsDto> CancelByUserAsync(int orderId, int userId);
    Task<List<LookupDto>> GetStatusesAsync();
    Task<List<LookupDto>> GetDeliveryMethodsAsync();
}

public class OrderService : IOrderService
{
    private readonly MarketplaceDbContext _db;

    public OrderService(MarketplaceDbContext db) => _db = db;

    // ------------------------- Оформление заказа -------------------------

    public async Task<OrderDetailsDto> CheckoutCartAsync(int userId, CheckoutRequest request)
    {
        var cartLines = await _db.CartItems.AsNoTracking()
            .Where(c => c.UserId == userId)
            .Select(c => new OrderLine(c.ProductId, c.Quantity))
            .ToListAsync();

        if (cartLines.Count == 0)
            throw ApiException.BadRequest("Корзина пуста.");

        return await CreateOrderAsync(userId, cartLines, request, clearCart: true);
    }

    public Task<OrderDetailsDto> BuyNowAsync(int userId, BuyNowRequest request)
    {
        if (request.Quantity <= 0)
            throw ApiException.BadRequest("Количество должно быть больше нуля.");

        return CreateOrderAsync(userId, new List<OrderLine> { new(request.ProductId, request.Quantity) },
            request, clearCart: false);
    }

    private record OrderLine(int ProductId, int Quantity);

    /// <summary>
    /// Создание заказа в одной транзакции:
    /// 1) проверяем товары и считаем сумму по текущим ценам;
    /// 2) проверяем способ получения (правило 600 ₽, адрес / ПВЗ);
    /// 3) атомарно списываем остатки (UPDATE ... WHERE StockQuantity >= qty);
    /// 4) сохраняем заказ с ценой на момент покупки; при оформлении корзины — чистим её.
    /// </summary>
    private async Task<OrderDetailsDto> CreateOrderAsync(int userId, List<OrderLine> lines,
        CheckoutRequest delivery, bool clearCart)
    {
        var ids = lines.Select(l => l.ProductId).ToList();
        var products = await _db.Products.AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        decimal total = 0;
        foreach (var line in lines)
        {
            if (!products.TryGetValue(line.ProductId, out var p))
                throw ApiException.NotFound($"Товар #{line.ProductId} не найден.");
            if (!p.IsAvailable)
                throw ApiException.Conflict($"Товар «{p.Name}» недоступен для покупки.");
            if (p.StockQuantity < line.Quantity)
                throw ApiException.Conflict($"Товара «{p.Name}» на складе только {p.StockQuantity} шт.");
            total += p.Price * line.Quantity;
        }

        await ValidateDeliveryAsync(delivery, total);

        await using var tx = await _db.Database.BeginTransactionAsync();

        foreach (var line in lines)
        {
            // Атомарное списание: если остаток уже меньше — строка не обновится
            var updated = await _db.Products
                .Where(p => p.Id == line.ProductId && p.IsAvailable && p.StockQuantity >= line.Quantity)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity, p => p.StockQuantity - line.Quantity));

            if (updated == 0)
                throw ApiException.Conflict($"Товар «{products[line.ProductId].Name}» только что закончился.");
        }

        var order = new Order
        {
            UserId = userId,
            CreatedAt = DateTime.Now,
            StatusId = OrderStatusIds.Created,
            DeliveryMethodId = delivery.DeliveryMethodId,
            DeliveryAddress = delivery.DeliveryMethodId == DeliveryMethodIds.Courier ? delivery.DeliveryAddress!.Trim() : null,
            PickupPointId = delivery.DeliveryMethodId == DeliveryMethodIds.Pickup ? delivery.PickupPointId : null,
            Items = lines.Select(l => new OrderItem
            {
                ProductId = l.ProductId,
                Quantity = l.Quantity,
                UnitPrice = products[l.ProductId].Price   // фиксируем цену на момент покупки
            }).ToList()
        };
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        if (clearCart)
            await _db.CartItems.Where(c => c.UserId == userId).ExecuteDeleteAsync();

        await tx.CommitAsync();

        return await GetOrderAsync(order.Id, userId);
    }

    private async Task ValidateDeliveryAsync(CheckoutRequest d, decimal total)
    {
        switch (d.DeliveryMethodId)
        {
            case DeliveryMethodIds.Courier:
                if (!BusinessRules.IsCourierAllowed(total))
                    throw ApiException.BadRequest(
                        $"Доставка по адресу доступна для заказов от {BusinessRules.CourierDeliveryMinAmount:0} ₽. Выберите ПВЗ.");
                if (string.IsNullOrWhiteSpace(d.DeliveryAddress))
                    throw ApiException.BadRequest("Укажите адрес доставки.");
                break;

            case DeliveryMethodIds.Pickup:
                if (d.PickupPointId is null ||
                    !await _db.PickupPoints.AnyAsync(p => p.Id == d.PickupPointId && p.IsActive))
                    throw ApiException.BadRequest("Выберите действующий пункт выдачи.");
                break;

            default:
                throw ApiException.BadRequest("Выберите способ получения.");
        }
    }

    // ------------------------------ Просмотр ------------------------------

    public async Task<List<OrderSummaryDto>> GetUserOrdersAsync(int userId, bool newestFirst)
    {
        var query = _db.Orders.AsNoTracking().Where(o => o.UserId == userId);
        query = newestFirst
            ? query.OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id)
            : query.OrderBy(o => o.CreatedAt).ThenBy(o => o.Id);
        return await query.Select(Mapping.ToOrderSummary).ToListAsync();
    }

    public async Task<List<OrderSummaryDto>> GetAllOrdersAsync(int? statusId, bool newestFirst)
    {
        var query = _db.Orders.AsNoTracking();
        if (statusId is > 0)
            query = query.Where(o => o.StatusId == statusId);
        query = newestFirst
            ? query.OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id)
            : query.OrderBy(o => o.CreatedAt).ThenBy(o => o.Id);
        return await query.Select(Mapping.ToOrderSummary).ToListAsync();
    }

    /// <param name="ownerUserId">Если задан — заказ должен принадлежать этому пользователю.</param>
    public async Task<OrderDetailsDto> GetOrderAsync(int orderId, int? ownerUserId)
    {
        var order = await _db.Orders.AsNoTracking()
            .Include(o => o.User)
            .Include(o => o.Status)
            .Include(o => o.DeliveryMethod)
            .Include(o => o.PickupPoint)
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == orderId)
            ?? throw ApiException.NotFound("Заказ не найден.");

        if (ownerUserId.HasValue && order.UserId != ownerUserId.Value)
            throw ApiException.NotFound("Заказ не найден.");

        return new OrderDetailsDto
        {
            Id = order.Id,
            CreatedAt = order.CreatedAt,
            UserLogin = order.User.Login,
            StatusId = order.StatusId,
            StatusName = order.Status.Name,
            DeliveryMethodId = order.DeliveryMethodId,
            DeliveryMethodName = order.DeliveryMethod.Name,
            DeliveryAddress = order.DeliveryAddress,
            PickupPointName = order.PickupPoint?.Name,
            PickupPointAddress = order.PickupPoint?.Address,
            Items = order.Items.Select(i => new OrderItemDto
            {
                ProductId = i.ProductId,
                ProductName = i.Product.Name,
                ImagePath = i.Product.ImagePath,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList(),
            TotalAmount = order.Items.Sum(i => i.UnitPrice * i.Quantity),
            ItemsCount = order.Items.Sum(i => i.Quantity)
        };
    }

    // ------------------------------ Статусы ------------------------------

    public async Task<OrderDetailsDto> ChangeStatusAsync(int orderId, int statusId)
    {
        if (!await _db.OrderStatuses.AnyAsync(s => s.Id == statusId))
            throw ApiException.BadRequest("Неизвестный статус.");

        var order = await _db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == orderId)
                    ?? throw ApiException.NotFound("Заказ не найден.");

        if (order.StatusId == OrderStatusIds.Cancelled && statusId != OrderStatusIds.Cancelled)
            throw ApiException.Conflict("Отменённый заказ нельзя вернуть в работу — оформите новый.");

        await using var tx = await _db.Database.BeginTransactionAsync();

        // При отмене возвращаем товары на склад
        if (statusId == OrderStatusIds.Cancelled && order.StatusId != OrderStatusIds.Cancelled)
            await ReturnToStockAsync(order);

        order.StatusId = statusId;
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return await GetOrderAsync(orderId, null);
    }

    /// <summary>Пользователь может сам отменить заказ, пока он в статусе «Оформлен».</summary>
    public async Task<OrderDetailsDto> CancelByUserAsync(int orderId, int userId)
    {
        var order = await _db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId)
                    ?? throw ApiException.NotFound("Заказ не найден.");
        if (order.StatusId != OrderStatusIds.Created)
            throw ApiException.Conflict("Отменить можно только заказ в статусе «Оформлен».");

        await ChangeStatusAsync(orderId, OrderStatusIds.Cancelled);
        return await GetOrderAsync(orderId, userId);
    }

    private async Task ReturnToStockAsync(Order order)
    {
        foreach (var item in order.Items)
        {
            await _db.Products
                .Where(p => p.Id == item.ProductId)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity, p => p.StockQuantity + item.Quantity));
        }
    }

    // ---------------------------- Справочники ----------------------------

    public Task<List<LookupDto>> GetStatusesAsync() =>
        _db.OrderStatuses.AsNoTracking().OrderBy(s => s.Id)
            .Select(s => new LookupDto { Id = s.Id, Name = s.Name }).ToListAsync();

    public Task<List<LookupDto>> GetDeliveryMethodsAsync() =>
        _db.DeliveryMethods.AsNoTracking().OrderBy(s => s.Id)
            .Select(s => new LookupDto { Id = s.Id, Name = s.Name }).ToListAsync();
}
