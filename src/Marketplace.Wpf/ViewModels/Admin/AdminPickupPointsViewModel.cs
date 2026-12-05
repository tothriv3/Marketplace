using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Infrastructure;
using Marketplace.Wpf.Services;
using Microsoft.Win32;

namespace Marketplace.Wpf.ViewModels.Admin;

public class AdminPickupPointsViewModel : ViewModelBase
{
    private PickupPointDto? _selected;
    private string _name = "", _address = "", _hours = "";
    private bool _isActive = true;

    public AdminPickupPointsViewModel()
    {
        NewCommand = new RelayCommand(() => { Selected = null; Name = Address = Hours = ""; IsActive = true; });
        SaveCommand = new AsyncRelayCommand(SaveAsync);
    }

    public ObservableCollection<PickupPointDto> Items { get; } = new();

    public PickupPointDto? Selected
    {
        get => _selected;
        set
        {
            if (!SetProperty(ref _selected, value) || value is null) return;
            Name = value.Name;
            Address = value.Address;
            Hours = value.WorkingHours ?? "";
            IsActive = value.IsActive;
        }
    }

    public string Name { get => _name; set => SetProperty(ref _name, value); }
    public string Address { get => _address; set => SetProperty(ref _address, value); }
    public string Hours { get => _hours; set => SetProperty(ref _hours, value); }
    public bool IsActive { get => _isActive; set => SetProperty(ref _isActive, value); }

    public ICommand NewCommand { get; }
    public ICommand SaveCommand { get; }

    public override async Task LoadAsync()
    {
        var items = await App.Api.GetAsync<List<PickupPointDto>>("api/pickup-points?all=true");
        Items.Clear();
        foreach (var p in items) Items.Add(p);
    }

    private async Task SaveAsync()
    {
        var request = new PickupPointSaveRequest { Name = Name, Address = Address, WorkingHours = Hours, IsActive = IsActive };
        if (Selected is null)
            await App.Api.PostAsync<PickupPointDto>("api/pickup-points", request);
        else
            await App.Api.PutAsync<PickupPointDto>($"api/pickup-points/{Selected.Id}", request);

        Selected = null;
        Name = Address = Hours = "";
        IsActive = true;
        await LoadAsync();
    }
}
