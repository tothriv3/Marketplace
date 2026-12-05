using System.Windows;
using Marketplace.Wpf.Services;
using Marketplace.Wpf.ViewModels;

namespace Marketplace.Wpf;

public partial class App : Application
{
    /// <summary>Текущий пользователь (гость, пользователь или админ).</summary>
    public static Session Session { get; } = new();

    /// <summary>Клиент API — один на всё приложение.</summary>
    public static ApiClient Api { get; } = new(AppConfig.ApiBaseUrl, Session);

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Любая непредвиденная ошибка — сообщение вместо падения приложения
        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(args.Exception.Message, "Непредвиденная ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        var main = new MainViewModel();
        var window = new MainWindow { DataContext = main };
        window.Show();

        await main.LoadAsync();
    }
}
