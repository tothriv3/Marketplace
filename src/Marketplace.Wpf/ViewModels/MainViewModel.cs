using System.Windows.Input;
using Marketplace.Wpf.Infrastructure;
using Marketplace.Wpf.Services;
using Marketplace.Wpf.ViewModels.Admin;

namespace Marketplace.Wpf.ViewModels;

public class MainViewModel : ViewModelBase, INavigator
{
    private readonly Stack<ViewModelBase> _history = new();
    private ViewModelBase? _currentPage;

    public MainViewModel()
    {
        App.Session.Changed += OnSessionChanged;

        ShowCatalogCommand = new AsyncRelayCommand(() => NavigateAsync(new CatalogViewModel(this)));
        ShowFavoritesCommand = new AsyncRelayCommand(() => OpenProtectedAsync(() => new FavoritesViewModel(this)));
        ShowCartCommand = new AsyncRelayCommand(() => OpenProtectedAsync(() => new CartViewModel(this)));
        ShowOrdersCommand = new AsyncRelayCommand(() => OpenProtectedAsync(() => new OrdersViewModel(this)));
        ShowAdminCommand = new AsyncRelayCommand(() => NavigateAsync(new AdminViewModel(this)), () => IsAdmin);
        ShowLoginCommand = new AsyncRelayCommand(() => NavigateAsync(new LoginViewModel(this)));
        ShowRegisterCommand = new AsyncRelayCommand(() => NavigateAsync(new RegisterViewModel(this)));
        LogoutCommand = new AsyncRelayCommand(LogoutAsync);
    }

    public ViewModelBase? CurrentPage
    {
        get => _currentPage;
        private set => SetProperty(ref _currentPage, value);
    }

    public bool IsAuthenticated => App.Session.IsAuthenticated;
    public bool IsAdmin => App.Session.IsAdmin;
    public string UserTitle => App.Session.Current is { } u
        ? (u.Role == Shared.RoleNames.Admin ? $"👤 {u.Login} (админ)" : $"👤 {u.Login}")
        : "Гость";

    public ICommand ShowCatalogCommand { get; }
    public ICommand ShowFavoritesCommand { get; }
    public ICommand ShowCartCommand { get; }
    public ICommand ShowOrdersCommand { get; }
    public ICommand ShowAdminCommand { get; }
    public ICommand ShowLoginCommand { get; }
    public ICommand ShowRegisterCommand { get; }
    public ICommand LogoutCommand { get; }

    public override Task LoadAsync() => NavigateAsync(new CatalogViewModel(this), addToHistory: false);

    public async Task NavigateAsync(ViewModelBase page, bool addToHistory = true)
    {
        if (addToHistory && CurrentPage is not null)
            _history.Push(CurrentPage);

        CurrentPage = page;
        try
        {
            await page.LoadAsync();
        }
        catch (ApiClientException ex)
        {
            ShowError(ex.Message);
        }
    }

    public async Task GoBackAsync()
    {
        if (_history.Count == 0)
        {
            await NavigateAsync(new CatalogViewModel(this), addToHistory: false);
            return;
        }
        // Возвращаемся и обновляем данные (например, после покупки остатки изменились)
        await NavigateAsync(_history.Pop(), addToHistory: false);
    }

    public bool EnsureSignedIn()
    {
        if (App.Session.IsAuthenticated) return true;
        ShowInfo("Эта функция доступна после входа в аккаунт.");
        _ = NavigateAsync(new LoginViewModel(this));
        return false;
    }

    private Task OpenProtectedAsync(Func<ViewModelBase> createPage) =>
        EnsureSignedIn() ? NavigateAsync(createPage()) : Task.CompletedTask;

    private Task LogoutAsync()
    {
        App.Session.SignOut();
        _history.Clear();
        return NavigateAsync(new CatalogViewModel(this), addToHistory: false);
    }

    private void OnSessionChanged()
    {
        OnPropertyChanged(nameof(IsAuthenticated));
        OnPropertyChanged(nameof(IsAdmin));
        OnPropertyChanged(nameof(UserTitle));
    }
}
