using System.Windows;
using System.Windows.Input;
using AiChatDesktop.ViewModels.Dialogs;

namespace AiChatDesktop.Views.Dialogs
{
	/// <summary>
	/// Окно уведомления о доступном обновлении приложения.
	/// </summary>
	public partial class UpdateAvailableWindow : Window
	{
		#region Data
		#region Fields
		private readonly UpdateAvailableViewModel _viewModel;
		#endregion
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует окно уведомления об обновлении.
		/// </summary>
		/// <param name="viewModel">Модель представления окна.</param>
		public UpdateAvailableWindow(UpdateAvailableViewModel viewModel)
		{
			InitializeComponent();

			_viewModel = viewModel
				?? throw new ArgumentNullException(nameof(viewModel));
			DataContext = viewModel;
		}
		#endregion

		#region Private
		private void TitleBar_MouseLeftButtonDown(
			object sender,
			MouseButtonEventArgs e
		)
		{
			if (e.ButtonState == MouseButtonState.Pressed)
			{
				DragMove();
			}
		}

		private void CloseButton_Click(
			object sender,
			RoutedEventArgs e
		)
		{
			DialogResult = false;
		}

		private void UpdateButton_Click(
			object sender,
			RoutedEventArgs e
		)
		{
			if (!_viewModel.CanInstall)
			{
				return;
			}

			DialogResult = true;
		}
		#endregion
	}
}
