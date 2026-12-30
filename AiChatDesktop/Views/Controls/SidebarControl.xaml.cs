using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AiChatDesktop.Core.Models;
using AiChatDesktop.ViewModels;

namespace AiChatDesktop.Views.Controls
{
	/// <summary>
	/// Логика взаимодействия для SidebarControl.xaml
	/// </summary>
	public partial class SidebarControl : UserControl
	{
		#region .ctor
		/// <summary>
		/// Инициализирует боковую панель истории чатов.
		/// </summary>
		public SidebarControl()
		{
			InitializeComponent();
		}
		#endregion

		#region Private
		private void OnRenameVisibilityChanged(
			object sender,
			DependencyPropertyChangedEventArgs e
		)
		{
			if (sender is TextBox { DataContext: Chat { IsEditingTitle: true } } editor && (bool)e.NewValue)
			{
				editor.Focus();
				editor.SelectAll();
			}
		}

		private void TitleTextBox_KeyDown(
			object sender,
			KeyEventArgs e
		)
		{
			if (sender is not TextBox textBox || textBox.DataContext is not Chat chat)
			{
				return;
			}

			if (DataContext is not SidebarViewModel viewModel)
			{
				return;
			}

			if (e.Key == Key.Enter)
			{
				viewModel.SaveRenameCommand.Execute(chat);
				e.Handled = true;
			}
			else if (e.Key == Key.Escape)
			{
				viewModel.CancelRenameCommand.Execute(chat);
				e.Handled = true;
			}
		}

		private void TitleTextBox_LostFocus(
			object sender,
			System.Windows.RoutedEventArgs e
		)
		{
			if (sender is TextBox textBox
				&& textBox.DataContext is Chat chat
				&& DataContext is SidebarViewModel viewModel)
			{
				viewModel.SaveRenameCommand.Execute(chat);
			}
		}
		#endregion
	}
}
