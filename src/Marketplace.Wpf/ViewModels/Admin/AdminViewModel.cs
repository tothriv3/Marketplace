using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Infrastructure;
using Marketplace.Wpf.Services;
using Microsoft.Win32;

namespace Marketplace.Wpf.ViewModels.Admin;

/// <summary>Панель администратора: вкладки с отдельными ViewModel.</summary>
public class AdminViewModel : ViewModelBase
{
    public AdminViewModel(INavigator nav)
    {
        Products = new AdminProductsViewModel();
        Categories = new AdminCategoriesViewModel();
        PickupPoints = new AdminPickupPointsViewModel();
        Orders = new AdminOrdersViewModel();
        Reviews = new AdminReviewsViewModel(nav);
    }

    public AdminProductsViewModel Products { get; }
    public AdminCategoriesViewModel Categories { get; }
    public AdminPickupPointsViewModel PickupPoints { get; }
    public AdminOrdersViewModel Orders { get; }
    public AdminReviewsViewModel Reviews { get; }

    public override async Task LoadAsync()
    {
        await Products.LoadAsync();
        await Categories.LoadAsync();
        await PickupPoints.LoadAsync();
        await Orders.LoadAsync();
        await Reviews.LoadAsync();
    }
}
