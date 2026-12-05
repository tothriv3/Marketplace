using System.Collections.ObjectModel;
using System.Windows.Input;
using Marketplace.Shared;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Infrastructure;

namespace Marketplace.Wpf.ViewModels;

/// <summary>История заказов с сортировкой по дате.</summary>
public class OrdersViewModel : ViewModelBase
{
    private readonly INavigator _nav;
    private bool _newestFirst = true;

    public OrdersViewModel(INavigator nav)
    {
        _nav = nav;
        OpenOrderCommand = new AsyncRelayCommand(p => _nav.NavigateAsync(new OrderDetailsViewModel(_nav, ((OrderSummaryDto)p!).Id)));
    }

    public ObservableCollection<OrderSummaryDto> Orders { get; } = new();
    public bool IsEmpty => Orders.Count == 0;

    public List<string> SortOptions { get; } = new() { "Сначала новые", "Сначала старые" };

    public string SelectedSort
    {
        get => _newestFirst ? SortOptions[0] : SortOptions[1];
        set
        {
            var newest = value == SortOptions[0];
            if (newest == _newestFirst) return;
            _newestFirst = newest;
            OnPropertyChanged();
            _ = RunAsync(LoadAsync);
        }
    }

    public ICommand OpenOrderCommand { get; }

    public override async Task LoadAsync()
    {
        var orders = await App.Api.GetAsync<List<OrderSummaryDto>>($"api/orders?sort={(_newestFirst ? "newest" : "oldest")}");
        Orders.Clear();
        foreach (var o in orders) Orders.Add(o);
        OnPropertyChanged(nameof(IsEmpty));
    }
}
