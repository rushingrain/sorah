using Avalonia.Controls;
using Avalonia.Input;
using Sorah.ViewModels;

namespace Sorah.Views.Controls;

public partial class LoginDialogView : UserControl
{
    public LoginDialogView()
    {
        InitializeComponent();
    }

    private void OnBackdropPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is LoginDialogViewModel vm)
        {
            vm.CloseCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void OnCardPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        e.Handled = true;
    }
}
