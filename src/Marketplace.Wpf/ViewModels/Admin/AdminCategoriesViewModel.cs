using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Infrastructure;
using Marketplace.Wpf.Services;
using Microsoft.Win32;

namespace Marketplace.Wpf.ViewModels.Admin;

public class AdminCategoriesViewModel : ViewModelBase
{
    private CategoryDto? _selected;
    private string _name = "", _description = "";

    public AdminCategoriesViewModel()
    {
        NewCommand = new RelayCommand(() => { Selected = null; Name = Description = ""; });
        SaveCommand = new AsyncRelayCommand(SaveAsync);
    }

    public ObservableCollection<CategoryDto> Items { get; } = new();

    public CategoryDto? Selected
    {
        get => _selected;
        set
        {
            if (!SetProperty(ref _selected, value) || value is null) return;
            Name = value.Name;
            Description = value.Description ?? "";
        }
    }

    public string Name { get => _name; set => SetProperty(ref _name, value); }
    public string Description { get => _description; set => SetProperty(ref _description, value); }

    public ICommand NewCommand { get; }
    public ICommand SaveCommand { get; }

    public override async Task LoadAsync()
    {
        var items = await App.Api.GetAsync<List<CategoryDto>>("api/categories");
        Items.Clear();
        foreach (var c in items) Items.Add(c);
    }

    private async Task SaveAsync()
    {
        var request = new CategorySaveRequest { Name = Name, Description = Description };
        if (Selected is null)
            await App.Api.PostAsync<CategoryDto>("api/categories", request);
        else
            await App.Api.PutAsync<CategoryDto>($"api/categories/{Selected.Id}", request);

        Selected = null;
        Name = Description = "";
        await LoadAsync();
        ShowInfo("Категория сохранена. Обновите вкладку «Товары», чтобы увидеть её в списке.");
    }
}
