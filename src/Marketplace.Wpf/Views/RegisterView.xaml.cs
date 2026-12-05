using System.Windows;
using System.Windows.Controls;
using Marketplace.Wpf.ViewModels;

namespace Marketplace.Wpf.Views;

public partial class RegisterView : UserControl
{
    public RegisterView() => InitializeComponent();

    private void OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is RegisterViewModel vm)
            vm.Password = PasswordInput.Password;
    }

    private void OnConfirmChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is RegisterViewModel vm)
            vm.ConfirmPassword = ConfirmInput.Password;
    }
}
