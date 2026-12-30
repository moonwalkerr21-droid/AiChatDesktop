using System.Windows;
using AiChatDesktop.Themes;

namespace AiChatDesktop.Views.Dialogs
{
	/// <summary>
	/// Отображает диалог ввода значения.
	/// </summary>
	public partial class InputDialog : Window
	{
		#region Properties
		/// <summary>
		/// Возвращает введённый текст.
		/// </summary>
		public string Value => ValueTextBox.Text;
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует диалог ввода текста.
		/// </summary>
		/// <param name="prompt">Текст подсказки.</param>
		/// <param name="initialValue">Начальное значение.</param>
		public InputDialog(
			string prompt,
			string initialValue
		)
		{
			InitializeComponent();
			DialogAppearance.UseDarkCaption(this);
			PromptTextBlock.Text = prompt;
			ValueTextBox.Text = initialValue;
			Loaded += (_, _) =>
			{
				ValueTextBox.Focus();
				ValueTextBox.SelectAll();
			};
		}
		#endregion

		#region Private
		private void OkButton_Click(
			object sender,
			RoutedEventArgs e
		)
		{
			DialogResult = true;
			Close();
		}

		private void CancelButton_Click(
			object sender,
			RoutedEventArgs e
		)
		{
			DialogResult = false;
			Close();
		}
		#endregion
	}
}
