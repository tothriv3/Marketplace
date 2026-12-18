using System.Collections.ObjectModel;
using System.Windows.Input;
using Marketplace.Shared;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Infrastructure;

namespace Marketplace.Wpf.ViewModels;

/// <summary>Корзина: изменение количества, удаление, оформление.</summary>
public class CartViewModel : ViewModelBase
{
    private readonly INavigator _nav;
    private decimal _total;

    public CartViewModel(INavigator nav)
    {
        _nav = nav;
        IncreaseCommand = new AsyncRelayCommand(p => ChangeQuantityAsync((CartItemDto)p!, +1),
            p => p is CartItemDto i && i.Quantity < i.StockQuantity);
        DecreaseCommand = new AsyncRelayCommand(p => ChangeQuantityAsync((CartItemDto)p!, -1),
            p => p is CartItemDto { Quantity: > 1 });
        RemoveCommand = new AsyncRelayCommand(p => RemoveAsync((CartItemDto)p!));
        OpenProductCommand = new AsyncRelayCommand(p => _nav.NavigateAsync(new ProductDetailsViewModel(_nav, ((CartItemDto)p!).ProductId)));
        CheckoutCommand = new AsyncRelayCommand(CheckoutAsync, () => Items.Count > 0);
    }

    public ObservableCollection<CartItemDto> Items { get; } = new();
    public decimal Total { get => _total; private set => SetProperty(ref _total, value); }
    public bool IsEmpty => Items.Count == 0;

    public ICommand IncreaseCommand { get; }
    public ICommand DecreaseCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand OpenProductCommand { get; }
    public ICommand CheckoutCommand { get; }

    public override async Task LoadAsync() => Apply(await App.Api.GetAsync<CartDto>("api/cart"));

    private async Task ChangeQuantityAsync(CartItemDto item, int delta) =>
        Apply(await App.Api.PutAsync<CartDto>($"api/cart/{item.ProductId}",
            new CartUpdateRequest { Quantity = item.Quantity + delta }));

    private async Task RemoveAsync(CartItemDto item)
    {
        if (!Confirm($"Убрать «{item.ProductName}» из корзины?")) return;
        Apply(await App.Api.DeleteAsync<CartDto>($"api/cart/{item.ProductId}"));
    }

    private Task CheckoutAsync()
    {
        var unavailable = Items.FirstOrDefault(i => !i.CanBuy);
        if (unavailable is not null)
        {
            ShowError($"«{unavailable.ProductName}» сейчас нельзя купить в таком количестве. Измените количество или удалите товар.");
            return Task.CompletedTask;
        }
        return _nav.NavigateAsync(CheckoutViewModel.ForCart(_nav, Items.ToList(), Total));
    }

    private void Apply(CartDto cart)
    {
        Items.Clear();
        foreach (var i in cart.Items) Items.Add(i);
        Total = cart.TotalAmount;
        OnPropertyChanged(nameof(IsEmpty));
    }
}
