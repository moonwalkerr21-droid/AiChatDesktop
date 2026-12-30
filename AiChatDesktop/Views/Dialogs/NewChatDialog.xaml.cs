using System.Windows;
using AiChatDesktop.Core.Enums;
using AiChatDesktop.Themes;
using AiChatDesktop.ViewModels.Dialogs;

namespace AiChatDesktop.Views.Dialogs
{
	/// <summary>
	/// Логика взаимодействия для NewChatDialog.xaml.
	/// </summary>
	public partial class NewChatDialog : Window
	{
		#region Data
		#region Fields
		private readonly NewChatDialogViewModel _viewModel;
		#endregion
		#endregion

		#region Properties
		/// <summary>
		/// Идентификатор подключения нового чата.
		/// </summary>
		public Guid ProfileId => _viewModel.SelectedProfile.ProfileId;

		/// <summary>
		/// Формат API (провайдер), выбранный для нового чата.
		/// </summary>
		public ProviderType SelectedProvider => _viewModel.SelectedProvider;

		/// <summary>
		/// Идентификатор модели, выбранный/введённый пользователем.
		/// </summary>
		public string SelectedModelId => _viewModel.SelectedModelId;
		#endregion

		#region .ctor
		/// <summary>
		/// Создаёт диалог и подписывается на события ViewModel.
		/// </summary>
		/// <param name="viewModel">ViewModel диалога.</param>
		public NewChatDialog(NewChatDialogViewModel viewModel)
		{
			InitializeComponent();
			DialogAppearance.UseDarkCaption(this);
			_viewModel = viewModel
				?? throw new ArgumentNullException(nameof(viewModel));
			DataContext = viewModel;
			viewModel.DialogResultRequested += OnDialogResultRequested;
			Loaded += OnLoaded;
			Closed += (_, _) => _viewModel.StopLoading();
		}
		#endregion

		#region Private
		private async void OnLoaded(
			object sender,
			RoutedEventArgs e
		)
		{
			if (_viewModel.IsProxyMode && _viewModel.AvailableModels.Count == 0)
			{
				await _viewModel.LoadCatalogAsync();
			}
		}

		private void OnDialogResultRequested(
			object? sender,
			bool result
		)
		{
			DialogResult = result;
			Close();
		}
		#endregion
	}
}
