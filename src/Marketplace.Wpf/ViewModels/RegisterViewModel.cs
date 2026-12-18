using System.Windows.Input;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Infrastructure;

namespace Marketplace.Wpf.ViewModels;

public class RegisterViewModel : ViewModelBase
{
    private readonly INavigator _nav;
    private string _login = "";

    public RegisterViewModel(INavigator nav)
    {
        _nav = nav;
        RegisterCommand = new AsyncRelayCommand(RegisterAsync, () => !string.IsNullOrWhiteSpace(Login));
        GoToLoginCommand = new AsyncRelayCommand(() => _nav.NavigateAsync(new LoginViewModel(_nav)));
    }

    public string Login
    {
        get => _login;
        set => SetProperty(ref _login, value);
    }

    public string Password { get; set; } = "";
    public string ConfirmPassword { get; set; } = "";

    public ICommand RegisterCommand { get; }
    public ICommand GoToLoginCommand { get; }

    private async Task RegisterAsync()
    {
        // Быстрая проверка на клиенте; окончательная — на сервере
        if (Password.Length < 6)
        {
            ShowError("Пароль должен быть не короче 6 символов.");
            return;
        }
        if (Password != ConfirmPassword)
        {
            ShowError("Пароли не совпадают.");
            return;
        }

        AuthResponse? auth = null;
        var ok = await RunAsync(async () =>
            auth = await App.Api.PostAsync<AuthResponse>("api/auth/register", new RegisterRequest
            {
                Login = Login,
                Password = Password,
                ConfirmPassword = ConfirmPassword
            }));

        if (ok && auth is not null)
        {
            App.Session.SignIn(auth);
            ShowInfo($"Добро пожаловать, {auth.Login}!");
            await _nav.NavigateAsync(new CatalogViewModel(_nav), addToHistory: false);
        }
    }
}
