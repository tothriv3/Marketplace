using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Infrastructure;

namespace Marketplace.Wpf.ViewModels;

/// <summary>Каталог: поиск по названию, фильтры по категории и цене, сортировка. Доступен гостю.</summary>
public class CatalogViewModel : ViewModelBase
{
    private readonly INavigator _nav;
    private string _searchText = "";
    private string _minPrice = "";
    private string _maxPrice = "";
    private bool _onlyAvailable;
    private CategoryDto? _selectedCategory;
    private SortOption _selectedSort;
    private bool _suppressReload; // чтобы не дёргать API при программной смене фильтров

    public CatalogViewModel(INavigator nav)
    {
        _nav = nav;
        _selectedSort = SortOptions[0];

        SearchCommand = new AsyncRelayCommand(LoadProductsAsync);
        ResetCommand = new AsyncRelayCommand(ResetAsync);
        OpenProductCommand = new AsyncRelayCommand(p => _nav.NavigateAsync(new ProductDetailsViewModel(_nav, ((ProductDto)p!).Id)));
        AddToCartCommand = new AsyncRelayCommand(p => ProductActions.AddToCartAsync(_nav, (ProductDto)p!, 1));
        AddToFavoritesCommand = new AsyncRelayCommand(p => ProductActions.AddToFavoritesAsync(_nav, (ProductDto)p!));
        BuyNowCommand = new AsyncRelayCommand(p => ProductActions.BuyNowAsync(_nav, (ProductDto)p!, 1));
    }

    public ObservableCollection<ProductDto> Products { get; } = new();
    public ObservableCollection<CategoryDto> Categories { get; } = new();

    public List<SortOption> SortOptions { get; } = new()
    {
        new("name", "По названию"),
        new("price_asc", "Сначала дешёвые"),
        new("price_desc", "Сначала дорогие"),
        new("rating", "По рейтингу")
    };

    public string SearchText { get => _searchText; set => SetProperty(ref _searchText, value); }
    public string MinPrice { get => _minPrice; set => SetProperty(ref _minPrice, value); }
    public string MaxPrice { get => _maxPrice; set => SetProperty(ref _maxPrice, value); }

    public bool OnlyAvailable
    {
        get => _onlyAvailable;
        set { if (SetProperty(ref _onlyAvailable, value) && !_suppressReload) _ = LoadProductsAsync(); }
    }

    public CategoryDto? SelectedCategory
    {
        get => _selectedCategory;
        set { if (SetProperty(ref _selectedCategory, value) && !_suppressReload) _ = LoadProductsAsync(); }
    }

    public SortOption SelectedSort
    {
        get => _selectedSort;
        set { if (SetProperty(ref _selectedSort, value) && !_suppressReload) _ = LoadProductsAsync(); }
    }

    public ICommand SearchCommand { get; }
    public ICommand ResetCommand { get; }
    public ICommand OpenProductCommand { get; }
    public ICommand AddToCartCommand { get; }
    public ICommand AddToFavoritesCommand { get; }
    public ICommand BuyNowCommand { get; }

    public override async Task LoadAsync()
    {
        var categories = await App.Api.GetAsync<List<CategoryDto>>("api/categories");
        var selectedId = SelectedCategory?.Id ?? 0;   // при возврате «Назад» фильтр сохраняется

        _suppressReload = true;
        try
        {
            Categories.Clear();
            Categories.Add(new CategoryDto { Id = 0, Name = "Все категории" });
            foreach (var c in categories) Categories.Add(c);
            SelectedCategory = Categories.FirstOrDefault(c => c.Id == selectedId) ?? Categories[0];
        }
        finally
        {
            _suppressReload = false;
        }

        await LoadProductsAsync();
    }

    private async Task LoadProductsAsync()
    {
        if (!TryParsePrice(MinPrice, out var min) || !TryParsePrice(MaxPrice, out var max))
        {
            ShowError("Цена должна быть числом, например 150 или 99,90.");
            return;
        }

        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(SearchText)) query.Add("search=" + Uri.EscapeDataString(SearchText.Trim()));
        if (SelectedCategory is { Id: > 0 } cat) query.Add("categoryId=" + cat.Id);
        if (min.HasValue) query.Add("minPrice=" + min.Value.ToString(CultureInfo.InvariantCulture));
        if (max.HasValue) query.Add("maxPrice=" + max.Value.ToString(CultureInfo.InvariantCulture));
        if (OnlyAvailable) query.Add("onlyAvailable=true");
        query.Add("sort=" + SelectedSort.Key);

        await RunAsync(async () =>
        {
            var items = await App.Api.GetAsync<List<ProductDto>>("api/products?" + string.Join("&", query));
            Products.Clear();
            foreach (var p in items) Products.Add(p);
        });
    }

    private async Task ResetAsync()
    {
        _suppressReload = true;
        try
        {
            SearchText = MinPrice = MaxPrice = "";
            OnlyAvailable = false;
            SelectedCategory = Categories.FirstOrDefault();
            SelectedSort = SortOptions[0];
        }
        finally
        {
            _suppressReload = false;
        }
        await LoadProductsAsync();
    }

    private static bool TryParsePrice(string text, out decimal? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text)) return true;
        var normalized = text.Trim().Replace(',', '.');
        if (decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out var v) && v >= 0)
        {
            value = v;
            return true;
        }
        return false;
    }
}
