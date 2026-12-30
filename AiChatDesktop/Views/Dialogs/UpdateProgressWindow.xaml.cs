using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using AiChatDesktop.ViewModels.Dialogs;

namespace AiChatDesktop.Views.Dialogs
{
	/// <summary>
	/// Окно отображения прогресса установки обновления.
	/// </summary>
	public partial class UpdateProgressWindow : Window
	{
		#region Data
		#region Fields
		private readonly UpdateProgressViewModel _viewModel;
		#endregion
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует окно прогресса установки.
		/// </summary>
		/// <param name="viewModel">Модель представления окна.</param>
		public UpdateProgressWindow(UpdateProgressViewModel viewModel)
		{
			InitializeComponent();

			_viewModel = viewModel
				?? throw new ArgumentNullException(nameof(viewModel));
			DataContext = viewModel;

			Closing += OnWindowClosing;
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
			if (_viewModel.IsCompleted)
			{
				Close();
			}
		}

		private void OnWindowClosing(
			object? sender,
			CancelEventArgs e
		)
		{
			if (!_viewModel.IsCompleted
				&& !Dispatcher.HasShutdownStarted)
			{
				e.Cancel = true;
			}
		}
		#endregion
	}
}
