using System.Windows.Input;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Infrastructure;

namespace Marketplace.Wpf.ViewModels;

public class LoginViewModel : ViewModelBase
{
    private readonly INavigator _nav;
    private string _login = "";

    public LoginViewModel(INavigator nav)
    {
        _nav = nav;
        LoginCommand = new AsyncRelayCommand(LoginAsync,
            () => !string.IsNullOrWhiteSpace(Login) && !string.IsNullOrEmpty(Password));
        GoToRegisterCommand = new AsyncRelayCommand(() => _nav.NavigateAsync(new RegisterViewModel(_nav)));
    }

    public string Login
    {
        get => _login;
        set => SetProperty(ref _login, value);
    }

    /// <summary>PasswordBox не поддерживает привязку — значение передаёт code-behind.</summary>
    public string Password { get; set; } = "";

    public ICommand LoginCommand { get; }
    public ICommand GoToRegisterCommand { get; }

    private async Task LoginAsync()
    {
        AuthResponse? auth = null;
        var ok = await RunAsync(async () =>
            auth = await App.Api.PostAsync<AuthResponse>("api/auth/login",
                new LoginRequest { Login = Login, Password = Password }));

        if (ok && auth is not null)
        {
            App.Session.SignIn(auth);
            await _nav.NavigateAsync(new CatalogViewModel(_nav), addToHistory: false);
        }
    }
}
