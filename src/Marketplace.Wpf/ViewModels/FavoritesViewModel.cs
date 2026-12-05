using System.Collections.ObjectModel;
using System.Windows.Input;
using Marketplace.Shared;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Infrastructure;

namespace Marketplace.Wpf.ViewModels;

/// <summary>Избранное: удалить или перенести в корзину.</summary>
public class FavoritesViewModel : ViewModelBase
{
    private readonly INavigator _nav;

    public FavoritesViewModel(INavigator nav)
    {
        _nav = nav;
        RemoveCommand = new AsyncRelayCommand(p => RemoveAsync((ProductDto)p!));
        MoveToCartCommand = new AsyncRelayCommand(p => MoveToCartAsync((ProductDto)p!), p => p is ProductDto { CanBuy: true });
        OpenProductCommand = new AsyncRelayCommand(p => _nav.NavigateAsync(new ProductDetailsViewModel(_nav, ((ProductDto)p!).Id)));
    }

    public ObservableCollection<ProductDto> Products { get; } = new();
    public bool IsEmpty => Products.Count == 0;

    public ICommand RemoveCommand { get; }
    public ICommand MoveToCartCommand { get; }
    public ICommand OpenProductCommand { get; }

    public override async Task LoadAsync()
    {
        var items = await App.Api.GetAsync<List<ProductDto>>("api/favorites");
        Products.Clear();
        foreach (var p in items) Products.Add(p);
        OnPropertyChanged(nameof(IsEmpty));
    }

    private async Task RemoveAsync(ProductDto product)
    {
        await App.Api.DeleteAsync($"api/favorites/{product.Id}");
        await LoadAsync();
    }

    private async Task MoveToCartAsync(ProductDto product)
    {
        await App.Api.PostAsync($"api/favorites/{product.Id}/move-to-cart");
        await LoadAsync();
        ShowInfo($"«{product.Name}» перенесён в корзину.");
    }
}
