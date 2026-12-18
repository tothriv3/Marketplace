namespace Marketplace.Shared.Dtos;

public class CartItemDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string? ImagePath { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public int StockQuantity { get; set; }
    public bool IsAvailable { get; set; }

    public decimal LineTotal => UnitPrice * Quantity;
    public bool CanBuy => IsAvailable && StockQuantity >= Quantity;
}

public class CartDto
{
    public List<CartItemDto> Items { get; set; } = new();
    public decimal TotalAmount { get; set; }
}

public class CartAddRequest
{
    public int ProductId { get; set; }
    public int Quantity { get; set; } = 1;
}

public class CartUpdateRequest
{
    public int Quantity { get; set; }
}

/// <summary>Параметры получения заказа: доставка по адресу или ПВЗ.</summary>
public class CheckoutRequest
{
    public int DeliveryMethodId { get; set; }
    public string? DeliveryAddress { get; set; }
    public int? PickupPointId { get; set; }
}

/// <summary>"Купить сейчас" — один товар минуя корзину.</summary>
public class BuyNowRequest : CheckoutRequest
{
    public int ProductId { get; set; }
    public int Quantity { get; set; } = 1;
}

public class OrderSummaryDto
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public string UserLogin { get; set; } = "";
    public int StatusId { get; set; }
    public string StatusName { get; set; } = "";
    public int DeliveryMethodId { get; set; }
    public string DeliveryMethodName { get; set; } = "";
    public string? DeliveryAddress { get; set; }
    public string? PickupPointName { get; set; }
    public string? PickupPointAddress { get; set; }
    public decimal TotalAmount { get; set; }
    public int ItemsCount { get; set; }

    public string DeliveryInfo => DeliveryMethodId == DeliveryMethodIds.Courier
        ? $"Доставка: {DeliveryAddress}"
        : $"ПВЗ: {PickupPointName} ({PickupPointAddress})";
}

public class OrderItemDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string? ImagePath { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }   // цена на момент покупки
    public decimal LineTotal => UnitPrice * Quantity;
}

public class OrderDetailsDto : OrderSummaryDto
{
    public List<OrderItemDto> Items { get; set; } = new();
}

public class OrderStatusUpdateRequest
{
    public int StatusId { get; set; }
}
