using System.ComponentModel;
using System.Windows;
using AiChatDesktop.Themes;
using AiChatDesktop.ViewModels.Dialogs;

namespace AiChatDesktop.Views.Dialogs
{
	/// <summary>
	/// Логика окна настроек.
	/// </summary>
	public partial class SettingsWindow : Window
	{
		#region Data
		#region Fields
		private readonly SettingsViewModel _viewModel;
		#endregion
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует окно настроек подключения.
		/// </summary>
		/// <param name="viewModel">Модель представления настроек.</param>
		public SettingsWindow(SettingsViewModel viewModel)
		{
			InitializeComponent();
			DialogAppearance.UseDarkCaption(this);

			_viewModel = viewModel
				?? throw new ArgumentNullException(nameof(viewModel));
			DataContext = viewModel;

			ApiKeyPasswordBox.Password = viewModel.ApiKey;

			viewModel.PropertyChanged += OnViewModelPropertyChanged;
			viewModel.Saved += OnSaved;
			viewModel.Cancelled += OnCancelled;
			Closed += OnWindowClosed;
		}
		#endregion

		#region Private
		private void ApiKeyPasswordBox_PasswordChanged(
			object sender,
			RoutedEventArgs e
		)
		{
			if (_viewModel.ApiKey != ApiKeyPasswordBox.Password)
			{
				_viewModel.ApiKey = ApiKeyPasswordBox.Password;
			}
		}

		private void OnViewModelPropertyChanged(
			object? sender,
			PropertyChangedEventArgs e
		)
		{
			if ((e.PropertyName == nameof(SettingsViewModel.ApiKey)
				|| e.PropertyName == nameof(SettingsViewModel.IsApiKeyVisible))
				&& !_viewModel.IsApiKeyVisible
				&& ApiKeyPasswordBox.Password != _viewModel.ApiKey)
			{
				ApiKeyPasswordBox.Password = _viewModel.ApiKey;
			}
		}

		private void OnSaved(
			object? sender,
			EventArgs e
		)
		{
			DialogResult = true;
			Close();
		}

		private void OnCancelled(
			object? sender,
			EventArgs e
		)
		{
			DialogResult = false;
			Close();
		}

		private void OnWindowClosed(
			object? sender,
			EventArgs e
		)
		{
			_viewModel.PropertyChanged -= OnViewModelPropertyChanged;
			_viewModel.Saved -= OnSaved;
			_viewModel.Cancelled -= OnCancelled;
			Closed -= OnWindowClosed;
		}
		#endregion
	}
}
