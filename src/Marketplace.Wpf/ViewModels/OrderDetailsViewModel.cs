using System.Collections.ObjectModel;
using System.Windows.Input;
using Marketplace.Shared;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Infrastructure;

namespace Marketplace.Wpf.ViewModels;

/// <summary>Состав заказа: товары, количество, цена на момент покупки, итог.</summary>
public class OrderDetailsViewModel : ViewModelBase
{
    private readonly INavigator _nav;
    private readonly int _orderId;
    private OrderDetailsDto? _order;

    public OrderDetailsViewModel(INavigator nav, int orderId)
    {
        _nav = nav;
        _orderId = orderId;
        BackCommand = new AsyncRelayCommand(() => _nav.GoBackAsync());
        CancelOrderCommand = new AsyncRelayCommand(CancelAsync, () => CanCancel);
    }

    public OrderDetailsDto? Order
    {
        get => _order;
        private set
        {
            SetProperty(ref _order, value);
            OnPropertyChanged(nameof(CanCancel));
        }
    }

    public bool CanCancel => Order?.StatusId == OrderStatusIds.Created;

    public ICommand BackCommand { get; }
    public ICommand CancelOrderCommand { get; }

    public override async Task LoadAsync() =>
        Order = await App.Api.GetAsync<OrderDetailsDto>($"api/orders/{_orderId}");

    private async Task CancelAsync()
    {
        if (!Confirm($"Отменить заказ №{_orderId}?")) return;
        Order = await App.Api.PostAsync<OrderDetailsDto>($"api/orders/{_orderId}/cancel");
    }
}
