using System.Collections.ObjectModel;
using System.Windows.Input;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Infrastructure;

namespace Marketplace.Wpf.ViewModels;

/// <summary>Карточка товара: описание, покупка, избранное, отзывы.</summary>
public class ProductDetailsViewModel : ViewModelBase
{
    private readonly INavigator _nav;
    private readonly int _productId;
    private ProductDto? _product;
    private int _quantity = 1;
    private int _myRating = 5;
    private string _myComment = "";

    public ProductDetailsViewModel(INavigator nav, int productId)
    {
        _nav = nav;
        _productId = productId;

        BackCommand = new AsyncRelayCommand(() => _nav.GoBackAsync());
        IncreaseCommand = new RelayCommand(() => Quantity++, () => Product is not null && Quantity < Product.StockQuantity);
        DecreaseCommand = new RelayCommand(() => Quantity--, () => Quantity > 1);
        AddToCartCommand = new AsyncRelayCommand(() => ProductActions.AddToCartAsync(_nav, Product!, Quantity), () => Product is not null);
        BuyNowCommand = new AsyncRelayCommand(() => ProductActions.BuyNowAsync(_nav, Product!, Quantity), () => Product is not null);
        AddToFavoritesCommand = new AsyncRelayCommand(() => ProductActions.AddToFavoritesAsync(_nav, Product!), () => Product is not null);
        SubmitReviewCommand = new AsyncRelayCommand(SubmitReviewAsync);
        DeleteReviewCommand = new AsyncRelayCommand(p => DeleteReviewAsync((ReviewDto)p!));
    }

    public ProductDto? Product
    {
        get => _product;
        private set => SetProperty(ref _product, value);
    }

    public ObservableCollection<ReviewDto> Reviews { get; } = new();
    public int[] RatingOptions { get; } = { 5, 4, 3, 2, 1 };

    public int Quantity { get => _quantity; set => SetProperty(ref _quantity, value); }
    public int MyRating { get => _myRating; set => SetProperty(ref _myRating, value); }
    public string MyComment { get => _myComment; set => SetProperty(ref _myComment, value); }

    public bool IsAuthenticated => App.Session.IsAuthenticated;
    public bool IsAdmin => App.Session.IsAdmin;

    public ICommand BackCommand { get; }
    public ICommand IncreaseCommand { get; }
    public ICommand DecreaseCommand { get; }
    public ICommand AddToCartCommand { get; }
    public ICommand BuyNowCommand { get; }
    public ICommand AddToFavoritesCommand { get; }
    public ICommand SubmitReviewCommand { get; }
    public ICommand DeleteReviewCommand { get; }

    public override async Task LoadAsync()
    {
        Product = await App.Api.GetAsync<ProductDto>($"api/products/{_productId}");
        var reviews = await App.Api.GetAsync<List<ReviewDto>>($"api/products/{_productId}/reviews");
        Reviews.Clear();
        foreach (var r in reviews) Reviews.Add(r);

        // Если пользователь уже оставлял отзыв — подставим его для редактирования
        var mine = reviews.FirstOrDefault(r => r.UserId == App.Session.Current?.UserId);
        if (mine is not null)
        {
            MyRating = mine.Rating;
            MyComment = mine.Comment ?? "";
        }
    }

    private async Task SubmitReviewAsync()
    {
        if (!_nav.EnsureSignedIn()) return;
        await App.Api.PostAsync<ReviewDto>($"api/products/{_productId}/reviews",
            new ReviewCreateRequest { Rating = MyRating, Comment = MyComment });
        await LoadAsync(); // обновить список и средний рейтинг
        ShowInfo("Спасибо за отзыв!");
    }

    private async Task DeleteReviewAsync(ReviewDto review)
    {
        if (!Confirm($"Удалить отзыв пользователя {review.UserLogin}?")) return;
        await App.Api.DeleteAsync($"api/admin/reviews/{review.Id}");
        await LoadAsync();
    }
}
