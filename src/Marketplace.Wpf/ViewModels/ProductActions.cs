using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Infrastructure;

namespace Marketplace.Wpf.ViewModels;

/// <summary>Действия с товаром, общие для каталога, карточки товара и избранного.</summary>
public static class ProductActions
{
    public static async Task AddToCartAsync(INavigator nav, ProductDto product, int quantity)
    {
        if (!nav.EnsureSignedIn()) return;
        if (!product.CanBuy)
        {
            Notify("Этот товар сейчас купить нельзя.");
            return;
        }
        await App.Api.PostAsync<CartDto>("api/cart", new CartAddRequest { ProductId = product.Id, Quantity = quantity });
        Notify($"«{product.Name}» добавлен в корзину.");
    }

    public static async Task AddToFavoritesAsync(INavigator nav, ProductDto product)
    {
        if (!nav.EnsureSignedIn()) return;
        await App.Api.PostAsync($"api/favorites/{product.Id}");
        Notify($"«{product.Name}» в избранном.");
    }

    public static Task BuyNowAsync(INavigator nav, ProductDto product, int quantity)
    {
        if (!nav.EnsureSignedIn()) return Task.CompletedTask;
        if (!product.CanBuy)
        {
            Notify("Этот товар сейчас купить нельзя.");
            return Task.CompletedTask;
        }
        return nav.NavigateAsync(CheckoutViewModel.ForSingleProduct(nav, product, quantity));
    }

    private static void Notify(string text) =>
        System.Windows.MessageBox.Show(text, "GMWOG", System.Windows.MessageBoxButton.OK,
            System.Windows.MessageBoxImage.Information);
}
