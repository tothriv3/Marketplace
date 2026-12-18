using Marketplace.Shared;
using Marketplace.Shared.Dtos;
using Xunit;

namespace Marketplace.Tests;

/// <summary>Вычисляемые свойства DTO, на которые опирается интерфейс WPF.</summary>
public class DtoTests
{
    [Theory]
    [InlineData(true, 5, true)]
    [InlineData(true, 0, false)]
    [InlineData(false, 5, false)]
    public void Product_CanBuy_OnlyWhenAvailableAndInStock(bool isAvailable, int stock, bool expected)
    {
        var p = new ProductDto { IsAvailable = isAvailable, StockQuantity = stock };
        Assert.Equal(expected, p.CanBuy);
    }

    [Fact]
    public void Product_AvailabilityText_ExplainsWhyCannotBuy()
    {
        Assert.Equal("Недоступен для покупки", new ProductDto { IsAvailable = false, StockQuantity = 5 }.AvailabilityText);
        Assert.Equal("Нет в наличии", new ProductDto { IsAvailable = true, StockQuantity = 0 }.AvailabilityText);
        Assert.Equal("В наличии: 3 шт.", new ProductDto { IsAvailable = true, StockQuantity = 3 }.AvailabilityText);
    }

    [Fact]
    public void Product_PackText_ShownOnlyForPacks()
    {
        Assert.Null(new ProductDto { PackQuantity = null }.PackText);
        Assert.Equal("В упаковке: 10 шт.", new ProductDto { PackQuantity = 10 }.PackText);
    }

    [Fact]
    public void CartItem_LineTotal_IsPriceTimesQuantity()
    {
        var item = new CartItemDto { UnitPrice = 45m, Quantity = 3 };
        Assert.Equal(135m, item.LineTotal);
    }

    [Fact]
    public void CartItem_CanBuy_FalseWhenQuantityExceedsStock()
    {
        var item = new CartItemDto { IsAvailable = true, StockQuantity = 2, Quantity = 3 };
        Assert.False(item.CanBuy);
    }

    [Fact]
    public void OrderItem_LineTotal_UsesPriceAtPurchaseTime()
    {
        // В заказе №1 ручка куплена по 40 ₽, хотя сейчас стоит 45 ₽
        var item = new OrderItemDto { UnitPrice = 40m, Quantity = 3 };
        Assert.Equal(120m, item.LineTotal);
    }

    [Fact]
    public void Order_DeliveryInfo_DependsOnDeliveryMethod()
    {
        var courier = new OrderSummaryDto { DeliveryMethodId = DeliveryMethodIds.Courier, DeliveryAddress = "ул. Ленина, 5" };
        var pickup = new OrderSummaryDto { DeliveryMethodId = DeliveryMethodIds.Pickup, PickupPointName = "ПВЗ «Арбат»", PickupPointAddress = "ул. Арбат, 10" };

        Assert.Equal("Доставка: ул. Ленина, 5", courier.DeliveryInfo);
        Assert.Equal("ПВЗ: ПВЗ «Арбат» (ул. Арбат, 10)", pickup.DeliveryInfo);
    }

    [Theory]
    [InlineData(5, "★★★★★")]
    [InlineData(3, "★★★☆☆")]
    [InlineData(1, "★☆☆☆☆")]
    public void Review_Stars_ShowsRating(int rating, string expected)
    {
        Assert.Equal(expected, new ReviewDto { Rating = rating }.Stars);
    }
}
