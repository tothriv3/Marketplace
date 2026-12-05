using System.Collections.ObjectModel;
using System.Windows.Input;
using Marketplace.Shared;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Infrastructure;

namespace Marketplace.Wpf.ViewModels;

/// <summary>
/// Оформление заказа. Два режима: вся корзина или «купить сейчас» один товар.
/// Правило: доставка по адресу — от 600 ₽, иначе только ПВЗ.
/// </summary>
public class CheckoutViewModel : ViewModelBase
{
    private readonly INavigator _nav;
    private readonly int? _buyNowProductId;
    private bool _isCourier;
    private string _address = "";
    private PickupPointDto? _selectedPickupPoint;

    private CheckoutViewModel(INavigator nav, List<CartItemDto> lines, decimal total, int? buyNowProductId)
    {
        _nav = nav;
        _buyNowProductId = buyNowProductId;
        Lines = lines;
        Total = total;

        ConfirmCommand = new AsyncRelayCommand(ConfirmAsync);
        BackCommand = new AsyncRelayCommand(() => _nav.GoBackAsync());
    }

    public static CheckoutViewModel ForCart(INavigator nav, List<CartItemDto> items, decimal total) =>
        new(nav, items, total, null);

    public static CheckoutViewModel ForSingleProduct(INavigator nav, ProductDto product, int quantity) =>
        new(nav, new List<CartItemDto>
        {
            new()
            {
                ProductId = product.Id,
                ProductName = product.Name,
                ImagePath = product.ImagePath,
                UnitPrice = product.Price,
                Quantity = quantity,
                StockQuantity = product.StockQuantity,
                IsAvailable = product.IsAvailable
            }
        }, product.Price * quantity, product.Id);

    public List<CartItemDto> Lines { get; }
    public decimal Total { get; }
    public string Title => _buyNowProductId.HasValue ? "Покупка товара" : "Оформление корзины";

    public bool IsCourierAllowed => BusinessRules.IsCourierAllowed(Total);
    public string DeliveryHint => IsCourierAllowed
        ? "Доступны доставка по адресу и самовывоз."
        : $"Доставка по адресу — от {BusinessRules.CourierDeliveryMinAmount:0} ₽. Для этого заказа доступен только самовывоз из ПВЗ.";

    public bool IsCourier
    {
        get => _isCourier;
        set
        {
            if (SetProperty(ref _isCourier, value))
                OnPropertyChanged(nameof(IsPickup));
        }
    }

    public bool IsPickup
    {
        get => !_isCourier;
        set => IsCourier = !value;
    }

    public string Address { get => _address; set => SetProperty(ref _address, value); }

    public ObservableCollection<PickupPointDto> PickupPoints { get; } = new();

    public PickupPointDto? SelectedPickupPoint
    {
        get => _selectedPickupPoint;
        set => SetProperty(ref _selectedPickupPoint, value);
    }

    public ICommand ConfirmCommand { get; }
    public ICommand BackCommand { get; }

    public override async Task LoadAsync()
    {
        var points = await App.Api.GetAsync<List<PickupPointDto>>("api/pickup-points");
        PickupPoints.Clear();
        foreach (var p in points) PickupPoints.Add(p);
        SelectedPickupPoint = PickupPoints.FirstOrDefault();
    }

    private async Task ConfirmAsync()
    {
        if (IsCourier && !IsCourierAllowed) { ShowError(DeliveryHint); return; }
        if (IsCourier && string.IsNullOrWhiteSpace(Address)) { ShowError("Укажите адрес доставки."); return; }
        if (IsPickup && SelectedPickupPoint is null) { ShowError("Выберите пункт выдачи."); return; }

        var delivery = new CheckoutRequest
        {
            DeliveryMethodId = IsCourier ? DeliveryMethodIds.Courier : DeliveryMethodIds.Pickup,
            DeliveryAddress = IsCourier ? Address.Trim() : null,
            PickupPointId = IsPickup ? SelectedPickupPoint!.Id : null
        };

        OrderDetailsDto? order = null;
        var ok = await RunAsync(async () =>
        {
            order = _buyNowProductId is { } productId
                ? await App.Api.PostAsync<OrderDetailsDto>("api/orders/buy-now", new BuyNowRequest
                {
                    ProductId = productId,
                    Quantity = Lines[0].Quantity,
                    DeliveryMethodId = delivery.DeliveryMethodId,
                    DeliveryAddress = delivery.DeliveryAddress,
                    PickupPointId = delivery.PickupPointId
                })
                : await App.Api.PostAsync<OrderDetailsDto>("api/orders/checkout", delivery);
        });

        if (ok && order is not null)
        {
            ShowInfo($"Заказ №{order.Id} оформлен на сумму {order.TotalAmount:N2} ₽.");
            await _nav.NavigateAsync(new OrderDetailsViewModel(_nav, order.Id), addToHistory: false);
        }
    }
}
