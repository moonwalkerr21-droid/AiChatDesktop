using AiChatDesktop.ViewModels;
using System.Windows;

namespace AiChatDesktop.Views;

/// <summary>
/// Логика взаимодействия для SettingsWindow.xaml
/// </summary>
public partial class SettingsWindow : Window
{
    /// <summary>
    /// Инициализирует экземпляр типа <see cref="SettingsWindow"/>.
    /// </summary>
    /// <param name="viewModel">ViewModel окна настроек.</param>
    public SettingsWindow(SettingsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.Saved += OnSaved;
        viewModel.Cancelled += OnCancelled;
    }

    /// <summary>
    /// Закрывает окно с результатом true после успешного сохранения.
    /// </summary>
    private void OnSaved(object? sender, EventArgs e)
    {
        DialogResult = true;
        Close();
    }

    /// <summary>
    /// Закрывает окно с результатом false при отмене.
    /// </summary>
    private void OnCancelled(object? sender, EventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
