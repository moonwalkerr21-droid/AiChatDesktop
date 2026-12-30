using System.ComponentModel;
using System.Windows;
using AiChatDesktop.Infrastructure.Windowing;
using AiChatDesktop.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace AiChatDesktop.Views;

/// <summary>
/// Главное окно приложения с кастомной тёмной верхней панелью.
/// </summary>
public partial class MainWindow : Window
{
	private readonly MainWindowPlacement _placement;
	private readonly IServiceProvider _services;

	/// <summary>
	/// Создаёт главное окно и подписывается на события ViewModel.
	/// </summary>
	/// <param name="viewModel">Корневая ViewModel.</param>
	/// <param name="services">DI-контейнер.</param>
	public MainWindow(MainViewModel viewModel, IServiceProvider services)
	{
		InitializeComponent();
		DataContext = viewModel;
		_services = services;
		viewModel.SettingsRequested += OnSettingsRequested;
		viewModel.NewChatDialogRequested += OnNewChatDialogRequested;
		_placement = new MainWindowPlacement(this);
	}

	/// <inheritdoc />
	protected override void OnSourceInitialized(EventArgs e)
	{
		base.OnSourceInitialized(e);
		_placement.Initialize();
	}

	/// <inheritdoc />
	protected override void OnClosing(CancelEventArgs e)
	{
		if (DataContext is MainViewModel vm && !vm.Workspace.IsReady)
		{
			e.Cancel = true;
			return;
		}

		base.OnClosing(e);

		if (!e.Cancel)
		{
			_placement.Save();
		}
	}

	private void MinimizeButton_Click(object sender, RoutedEventArgs e)
	{
		WindowState = WindowState.Minimized;
	}

	private void MaximizeRestoreButton_Click(object sender, RoutedEventArgs e)
	{
		if (WindowState == WindowState.Maximized)
		{
			WindowState = WindowState.Normal;
		}
		else
		{
			WindowState = WindowState.Maximized;
		}
	}

	private void CloseButton_Click(object sender, RoutedEventArgs e)
	{
		Close();
	}

	private void OnSettingsRequested(object? sender, EventArgs e)
	{
		var w = _services.GetRequiredService<SettingsWindow>();
		w.Owner = this;
		if (w.ShowDialog() == true)
		{
			((MainViewModel)DataContext).RefreshProfile();
		}
	}

	private async void OnNewChatDialogRequested(object? sender, EventArgs e)
	{
		var dialog = _services.GetRequiredService<NewChatDialog>();
		dialog.Owner = this;
		if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.SelectedModelId))
		{
			await ((MainViewModel)DataContext).CreateChatWithModelAsync(
				dialog.SelectedProvider,
				dialog.SelectedModelId.Trim(),
				dialog.ProfileId);
		}
	}
}
