using System.IO;
using System.Windows;
using AiChatDesktop.Core.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AiChatDesktop.ViewModels
{
	/// <summary>
	/// ViewModel правой панели с кодом.
	/// </summary>
	public partial class CodePanelViewModel : ObservableObject
	{
		#region Data
		#region Consts
		private const string SaveFileFilter = "Текстовый файл (*.txt)|*.txt|Все файлы (*.*)|*.*";

		private const string DefaultFileName = "code.txt";
		#endregion

		#region Fields
		private readonly IFileDialogService _fileDialog;

		[ObservableProperty]
		private string _codeText = string.Empty;

		[ObservableProperty]
		private string _language = "C#";

		[ObservableProperty]
		private string _title = "Код";

		[ObservableProperty]
		private bool _isVisible;

		[ObservableProperty]
		private string? _errorMessage;
		#endregion
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует экземпляр типа <see cref="CodePanelViewModel" />.
		/// </summary>
		/// <param name="fileDialog">Сервис выбора файлов.</param>
		public CodePanelViewModel(IFileDialogService fileDialog)
		{
			_fileDialog = fileDialog
				?? throw new ArgumentNullException(nameof(fileDialog));
		}
		#endregion

		#region Public
		/// <summary>
		/// Показывает панель с переданным кодом.
		/// </summary>
		/// <param name="code">Исходный код.</param>
		/// <param name="language">Язык подсветки синтаксиса.</param>
		/// <param name="title">Заголовок окна.</param>
		public void Show(
			string code,
			string language = "C#",
			string title = "Код"
		)
		{
			CodeText = code ?? string.Empty;
			Language = language;
			Title = title;
			ErrorMessage = null;
			IsVisible = true;
		}

		/// <summary>
		/// Скрывает панель.
		/// </summary>
		public void Hide() => IsVisible = false;
		#endregion

		#region Private
		[RelayCommand]
		private void Copy()
		{
			if (string.IsNullOrEmpty(CodeText))
			{
				return;
			}

			try
			{
				Clipboard.SetText(CodeText);
			}
			catch (Exception ex)
			{
				ErrorMessage = ex.Message;
			}
		}

		[RelayCommand]
		private void SaveAs()
		{
			var path = _fileDialog.SaveFile(SaveFileFilter, "Сохранить код", DefaultFileName);
			if (path is null)
			{
				return;
			}

			try
			{
				File.WriteAllText(path, CodeText);
				ErrorMessage = null;
			}
			catch (Exception ex)
			{
				ErrorMessage = ex.Message;
			}
		}

		[RelayCommand]
		private void Close() => Hide();
		#endregion
	}
}
