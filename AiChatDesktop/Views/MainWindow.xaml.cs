using AiChatDesktop.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;

namespace AiChatDesktop.Views;

/// <summary>
/// Логика взаимодействия для MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly IServiceProvider _services;

    public MainWindow(MainViewModel viewModel, IServiceProvider services)
    {
        InitializeComponent();
        DataContext = viewModel;
        _services = services;
        viewModel.SettingsRequested += OnSettingsRequested;
        viewModel.NewChatDialogRequested += OnNewChatDialogRequested;
    }

    private void OnSettingsRequested(object? sender, EventArgs e)
    {
        var w = _services.GetRequiredService<SettingsWindow>();
        w.Owner = this;
        w.ShowDialog();
    }

    private void OnNewChatDialogRequested(object? sender, EventArgs e)
    {
        var dialog = _services.GetRequiredService<NewChatDialog>();
        dialog.Owner = this;
        if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.SelectedModelId))
        {
            ((MainViewModel)DataContext).CreateChatWithModel(dialog.SelectedProvider, dialog.SelectedModelId);
        }
    }
}
