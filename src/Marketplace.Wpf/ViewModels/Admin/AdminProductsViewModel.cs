using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Infrastructure;
using Marketplace.Wpf.Services;
using Microsoft.Win32;

namespace Marketplace.Wpf.ViewModels.Admin;

public class AdminProductsViewModel : ViewModelBase
{
    private ProductDto? _selected;
    private string _name = "", _description = "", _price = "", _stock = "", _pack = "";
    private string? _imagePath;
    private CategoryDto? _category;
    private bool _isAvailable = true;

    public AdminProductsViewModel()
    {
        NewCommand = new RelayCommand(ClearForm);
        SaveCommand = new AsyncRelayCommand(SaveAsync);
        ChooseImageCommand = new RelayCommand(ChooseImage);
        ApplyStockCommand = new AsyncRelayCommand(ApplyStockAsync, () => Selected is not null);
        ToggleAvailabilityCommand = new AsyncRelayCommand(p => ToggleAvailabilityAsync((ProductDto)p!));
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
    }

    public ObservableCollection<ProductDto> Products { get; } = new();
    public ObservableCollection<CategoryDto> Categories { get; } = new();

    /// <summary>Выбранный в таблице товар — его поля попадают в форму редактирования.</summary>
    public ProductDto? Selected
    {
        get => _selected;
        set
        {
            if (!SetProperty(ref _selected, value)) return;
            if (value is not null) FillForm(value);
            OnPropertyChanged(nameof(FormTitle));
        }
    }

    public string FormTitle => Selected is null ? "Новый товар" : $"Редактирование: #{Selected.Id}";

    public string Name { get => _name; set => SetProperty(ref _name, value); }
    public string Description { get => _description; set => SetProperty(ref _description, value); }
    public string Price { get => _price; set => SetProperty(ref _price, value); }
    public string Stock { get => _stock; set => SetProperty(ref _stock, value); }
    public string Pack { get => _pack; set => SetProperty(ref _pack, value); }
    public string? ImagePath { get => _imagePath; set => SetProperty(ref _imagePath, value); }
    public CategoryDto? Category { get => _category; set => SetProperty(ref _category, value); }
    public bool IsAvailable { get => _isAvailable; set => SetProperty(ref _isAvailable, value); }

    public ICommand NewCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand ChooseImageCommand { get; }
    public ICommand ApplyStockCommand { get; }
    public ICommand ToggleAvailabilityCommand { get; }
    public ICommand RefreshCommand { get; }

    public override async Task LoadAsync()
    {
        var categories = await App.Api.GetAsync<List<CategoryDto>>("api/categories");
        Categories.Clear();
        foreach (var c in categories) Categories.Add(c);

        var selectedId = Selected?.Id;
        var products = await App.Api.GetAsync<List<ProductDto>>("api/products?sort=name");
        Products.Clear();
        foreach (var p in products) Products.Add(p);

        Selected = Products.FirstOrDefault(p => p.Id == selectedId);
        if (Selected is null) ClearForm();
    }

    private void FillForm(ProductDto p)
    {
        Name = p.Name;
        Description = p.Description ?? "";
        Price = p.Price.ToString("0.##", CultureInfo.CurrentCulture);
        Stock = p.StockQuantity.ToString();
        Pack = p.PackQuantity?.ToString() ?? "";
        ImagePath = p.ImagePath;
        Category = Categories.FirstOrDefault(c => c.Id == p.CategoryId);
        IsAvailable = p.IsAvailable;
    }

    private void ClearForm()
    {
        _selected = null;
        OnPropertyChanged(nameof(Selected));
        OnPropertyChanged(nameof(FormTitle));
        Name = Description = Price = Pack = "";
        Stock = "0";
        ImagePath = null;
        Category = Categories.FirstOrDefault();
        IsAvailable = true;
    }

    private void ChooseImage()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Выберите изображение товара",
            Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp;*.gif"
        };
        if (dialog.ShowDialog() == true)
            ImagePath = ImageStorage.Import(dialog.FileName);
    }

    private async Task SaveAsync()
    {
        if (!TryBuildRequest(out var request, out var error))
        {
            ShowError(error);
            return;
        }

        var saved = Selected is null
            ? await App.Api.PostAsync<ProductDto>("api/products", request)
            : await App.Api.PutAsync<ProductDto>($"api/products/{Selected.Id}", request);

        _selected = saved; // чтобы после перезагрузки остался выбранным
        await LoadAsync();
        ShowInfo("Товар сохранён.");
    }

    private async Task ApplyStockAsync()
    {
        if (!int.TryParse(Stock, out var stock) || stock < 0)
        {
            ShowError("Остаток — целое число не меньше 0.");
            return;
        }
        await App.Api.PatchAsync<ProductDto>($"api/products/{Selected!.Id}/stock", new StockUpdateRequest { StockQuantity = stock });
        await LoadAsync();
    }

    private async Task ToggleAvailabilityAsync(ProductDto product)
    {
        await App.Api.PatchAsync<ProductDto>($"api/products/{product.Id}/availability",
            new AvailabilityUpdateRequest { IsAvailable = !product.IsAvailable });
        await LoadAsync();
    }

    private bool TryBuildRequest(out ProductSaveRequest request, out string error)
    {
        request = new ProductSaveRequest();
        error = "";

        if (string.IsNullOrWhiteSpace(Name)) { error = "Укажите название."; return false; }
        if (Category is null) { error = "Выберите категорию."; return false; }
        if (!decimal.TryParse(Price.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var price) || price < 0)
        { error = "Цена — неотрицательное число."; return false; }
        if (!int.TryParse(Stock, out var stock) || stock < 0) { error = "Остаток — целое число не меньше 0."; return false; }

        int? pack = null;
        if (!string.IsNullOrWhiteSpace(Pack))
        {
            if (!int.TryParse(Pack, out var p) || p <= 0) { error = "Штук в упаковке — целое число больше 0 (или пусто)."; return false; }
            pack = p;
        }

        request = new ProductSaveRequest
        {
            Name = Name.Trim(),
            Description = Description,
            Price = price,
            CategoryId = Category.Id,
            ImagePath = ImagePath,
            StockQuantity = stock,
            PackQuantity = pack,
            IsAvailable = IsAvailable
        };
        return true;
    }
}
