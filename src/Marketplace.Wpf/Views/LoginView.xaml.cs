using System.Windows;
using System.Windows.Controls;
using Marketplace.Wpf.ViewModels;

namespace Marketplace.Wpf.Views;

public partial class LoginView : UserControl
{
    public LoginView() => InitializeComponent();

    // PasswordBox.Password нельзя привязать через Binding (из соображений безопасности),
    // поэтому передаём значение во ViewModel вручную.
    private void OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is LoginViewModel vm)
            vm.Password = PasswordInput.Password;
    }
}
