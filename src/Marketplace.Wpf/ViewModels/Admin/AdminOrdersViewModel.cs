using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Infrastructure;
using Marketplace.Wpf.Services;
using Microsoft.Win32;

namespace Marketplace.Wpf.ViewModels.Admin;

public class AdminOrdersViewModel : ViewModelBase
{
    private OrderSummaryDto? _selected;
    private OrderDetailsDto? _details;
    private LookupDto? _filterStatus;
    private LookupDto? _newStatus;
    private bool _newestFirst = true;

    public AdminOrdersViewModel()
    {
        ApplyStatusCommand = new AsyncRelayCommand(ApplyStatusAsync, () => Selected is not null && NewStatus is not null);
        RefreshCommand = new AsyncRelayCommand(LoadOrdersAsync);
    }

    public ObservableCollection<OrderSummaryDto> Orders { get; } = new();
    public ObservableCollection<LookupDto> Statuses { get; } = new();        // для смены статуса
    public ObservableCollection<LookupDto> FilterStatuses { get; } = new();  // с пунктом «Все»

    public LookupDto? FilterStatus
    {
        get => _filterStatus;
        set { if (SetProperty(ref _filterStatus, value)) _ = RunAsync(LoadOrdersAsync); }
    }

    public bool NewestFirst
    {
        get => _newestFirst;
        set { if (SetProperty(ref _newestFirst, value)) _ = RunAsync(LoadOrdersAsync); }
    }

    public OrderSummaryDto? Selected
    {
        get => _selected;
        set
        {
            if (!SetProperty(ref _selected, value)) return;
            _ = RunAsync(LoadDetailsAsync);
        }
    }

    public OrderDetailsDto? Details { get => _details; private set => SetProperty(ref _details, value); }
    public LookupDto? NewStatus { get => _newStatus; set => SetProperty(ref _newStatus, value); }

    public ICommand ApplyStatusCommand { get; }
    public ICommand RefreshCommand { get; }

    public override async Task LoadAsync()
    {
        var statuses = await App.Api.GetAsync<List<LookupDto>>("api/lookups/order-statuses");
        Statuses.Clear();
        FilterStatuses.Clear();
        FilterStatuses.Add(new LookupDto { Id = 0, Name = "Все статусы" });
        foreach (var s in statuses)
        {
            Statuses.Add(s);
            FilterStatuses.Add(s);
        }
        _filterStatus = FilterStatuses[0];
        OnPropertyChanged(nameof(FilterStatus));
        await LoadOrdersAsync();
    }

    private async Task LoadOrdersAsync()
    {
        var statusPart = FilterStatus is { Id: > 0 } f ? $"&statusId={f.Id}" : "";
        var orders = await App.Api.GetAsync<List<OrderSummaryDto>>(
            $"api/admin/orders?sort={(NewestFirst ? "newest" : "oldest")}{statusPart}");
        var selectedId = Selected?.Id;
        Orders.Clear();
        foreach (var o in orders) Orders.Add(o);
        _selected = Orders.FirstOrDefault(o => o.Id == selectedId);
        OnPropertyChanged(nameof(Selected));
        await LoadDetailsAsync(); // очистка списка сбрасывает выделение — восстанавливаем панель деталей
    }

    private async Task LoadDetailsAsync()
    {
        if (Selected is null) { Details = null; return; }
        Details = await App.Api.GetAsync<OrderDetailsDto>($"api/orders/{Selected.Id}");
        NewStatus = Statuses.FirstOrDefault(s => s.Id == Details.StatusId);
    }

    private async Task ApplyStatusAsync()
    {
        if (NewStatus!.Id == Shared.OrderStatusIds.Cancelled &&
            !Confirm("Отменить заказ? Товары вернутся на склад."))
            return;

        Details = await App.Api.PatchAsync<OrderDetailsDto>($"api/admin/orders/{Selected!.Id}/status",
            new OrderStatusUpdateRequest { StatusId = NewStatus.Id });
        await LoadOrdersAsync();
    }
}
