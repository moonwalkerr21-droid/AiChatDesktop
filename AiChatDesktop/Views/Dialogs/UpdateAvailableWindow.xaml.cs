using AiChatDesktop.ViewModels.Dialogs;
using System.Windows;
using System.Windows.Input;

namespace AiChatDesktop.Views.Dialogs;

/// <summary>
/// Окно уведомления о доступном обновлении приложения.
/// </summary>
public partial class UpdateAvailableWindow : Window
{
    #region Data
    private readonly UpdateAvailableViewModel _viewModel;
    #endregion

    #region .ctor
    /// <summary>
    /// Инициализирует окно уведомления об обновлении.
    /// </summary>
    public UpdateAvailableWindow(UpdateAvailableViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        DataContext = viewModel;
    }
    #endregion

    #region Private
    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void UpdateButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_viewModel.CanInstall)
        {
            return;
        }

        DialogResult = true;
    }
    #endregion
}