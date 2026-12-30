using AiChatDesktop.Infrastructure.Windowing;
using AiChatDesktop.Themes;
using AiChatDesktop.ViewModels;
using AiChatDesktop.Views.Dialogs;
using Microsoft.Extensions.DependencyInjection;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AiChatDesktop.Views;

/// <summary>
/// Главное окно приложения с кастомной тёмной верхней панелью.
/// </summary>
public partial class MainWindow : Window
{
	private readonly MainWindowPlacement _placement;
	private readonly IServiceProvider _services;
	private bool _restoreSidebar;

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
		SizeChanged += (_, _) => FitPanels();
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

	private void OnStarter(object sender, RoutedEventArgs e)
	{
		if (sender is Button { Tag: string prompt })
		{
			Composer.InsertSuggestion(prompt);
		}
	}

	private void OnSidebarToggle(object sender, RoutedEventArgs e)
	{
		_restoreSidebar = false;

		if (SidebarToggle.IsChecked == true && CodeDrawer.IsVisible && !CanShowBothPanels())
		{
			((MainViewModel)DataContext).CodePanel.Hide();
		}

		SetSidebar(SidebarToggle.IsChecked == true);
	}

	private void OnDrawerVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
	{
		FitPanels();

		if ((bool)e.NewValue)
		{
			Motion.Enter(CodeDrawer, 46, 0);
		}
	}

	private bool CanShowBothPanels() => ActualWidth >= SidebarWrapper.Width + CodeDrawer.Width + 520;

	private void FitPanels()
	{
		CodeDrawer.Width = Math.Clamp(ActualWidth - 510, 390, 480);

		if (CodeDrawer.IsVisible && !CanShowBothPanels())
		{
			if (SidebarToggle.IsChecked == true)
			{
				_restoreSidebar = true;
				SetSidebar(false);
			}
		}
		else if (_restoreSidebar)
		{
			_restoreSidebar = false;
			SetSidebar(true);
		}
	}

	private void SetSidebar(bool open)
	{
		SidebarToggle.IsChecked = open;
		SidebarWrapper.IsEnabled = open;
		SidebarWrapper.IsHitTestVisible = open;

		var width = SidebarWrapper.Width;
		var start = (SidebarWrapper.RenderTransform as TranslateTransform)?.X ?? 0;
		var offset = new TranslateTransform(open ? 0 : -width, 0);
		SidebarWrapper.RenderTransform = offset;
		Conversation.Margin = new Thickness(open ? width : 0, 0, 0, 0);

		if (SystemParameters.ClientAreaAnimation)
		{
			offset.BeginAnimation(TranslateTransform.XProperty, Motion.Transition(offset.X, 230, start));
			Motion.Enter(Conversation, open ? -20 : 20, 0);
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
