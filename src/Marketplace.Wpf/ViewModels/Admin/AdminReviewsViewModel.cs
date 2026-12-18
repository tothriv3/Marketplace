using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Infrastructure;
using Marketplace.Wpf.Services;
using Microsoft.Win32;

namespace Marketplace.Wpf.ViewModels.Admin;

public class AdminReviewsViewModel : ViewModelBase
{
    private readonly INavigator _nav;

    public AdminReviewsViewModel(INavigator nav)
    {
        _nav = nav;
        DeleteCommand = new AsyncRelayCommand(p => DeleteAsync((ReviewDto)p!));
        OpenProductCommand = new AsyncRelayCommand(p => _nav.NavigateAsync(new ProductDetailsViewModel(_nav, ((ReviewDto)p!).ProductId)));
    }

    public ObservableCollection<ReviewDto> Items { get; } = new();

    public ICommand DeleteCommand { get; }
    public ICommand OpenProductCommand { get; }

    public override async Task LoadAsync()
    {
        var items = await App.Api.GetAsync<List<ReviewDto>>("api/admin/reviews");
        Items.Clear();
        foreach (var r in items) Items.Add(r);
    }

    private async Task DeleteAsync(ReviewDto review)
    {
        if (!Confirm($"Удалить отзыв {review.UserLogin} о «{review.ProductName}»?")) return;
        await App.Api.DeleteAsync($"api/admin/reviews/{review.Id}");
        await LoadAsync();
    }
}
