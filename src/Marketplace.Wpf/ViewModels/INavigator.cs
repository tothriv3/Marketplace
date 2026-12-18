using System.Windows.Input;
using Marketplace.Wpf.Infrastructure;
using Marketplace.Wpf.Services;

namespace Marketplace.Wpf.ViewModels;

/// <summary>Навигация между страницами. Страница = ViewModel, View подбирается по DataTemplate в App.xaml.</summary>
public interface INavigator
{
    Task NavigateAsync(ViewModelBase page, bool addToHistory = true);
    Task GoBackAsync();
    /// <summary>Проверить вход. Если гость — открыть страницу входа и вернуть false.</summary>
    bool EnsureSignedIn();
}
