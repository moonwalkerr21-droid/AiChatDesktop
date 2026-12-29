using AiChatDesktop.Models;
using AiChatDesktop.ViewModels;
using ICSharpCode.AvalonEdit.Document;
using ICSharpCode.AvalonEdit.Folding;
using Microsoft.Win32;
using System.Diagnostics.Metrics;
using System.IO;
using System.Security;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace AiChatDesktop.Views.Controls;

/// <summary>
/// Редактор промпта с компактным отображением больших вставок.
/// </summary>
public partial class PromptInputControl : UserControl
{
	#region Data
	private const int FoldThreshold = 12_000;
	private const long MaxFileBytes = 5L * 1024 * 1024;

	private static readonly string[] Extensions =
	[
		".cs", ".py", ".js", ".json", ".sql", ".txt",
		".xaml", ".xml", ".md", ".html", ".css"
	];

	private readonly FoldingManager _foldings;

	private bool _readingFiles;
	#endregion

	#region .ctor
	/// <summary>
	/// Инициализирует редактор и обработчики изменения документа.
	/// </summary>
	public PromptInputControl()
	{
		InitializeComponent();

		Editor.TextArea.ContextMenu = (ContextMenu)Resources["PromptMenu"];
		Editor.TextArea.Caret.CaretBrush = Editor.Foreground;

		Editor.Options.AllowScrollBelowDocument = false;
		Editor.Options.EnableHyperlinks = false;
		Editor.Options.EnableEmailHyperlinks = false;
		Editor.Options.CutCopyWholeLine = false;
		Editor.Options.EnableTextDragDrop = false;

		_foldings = FoldingManager.Install(Editor.TextArea);

		Editor.Document.Changed += OnDocumentChanged;
		Editor.TextChanged += OnTextChanged;
		Editor.TextArea.TextView.VisualLinesChanged += OnVisualLinesChanged;
	}
	#endregion

	#region Editor
	/// <summary>
	/// Клик по свободному месту внутри рамки переводит фокус в редактор.
	/// </summary>
	private void OnInputClick(
		object sender,
		MouseButtonEventArgs e)
	{
		if (ReferenceEquals(e.OriginalSource, sender))
		{
			Editor.TextArea.Focus();

			e.Handled = true;
		}
	}

	/// <summary>
	/// Автоматически сворачивает большие вставленные фрагменты.
	/// </summary>
	private void OnDocumentChanged(
		object? sender,
		DocumentChangeEventArgs e)
	{
		if (e.InsertionLength < FoldThreshold)
		{
			return;
		}

		// Сворачиваем только вставленный диапазон.
		// Исходный текст остаётся в документе.
		var start = e.Offset;
		var end = start + e.InsertionLength;

		foreach (var old in _foldings.AllFoldings
			.Where(item => item.StartOffset < end && item.EndOffset > start)
			.ToList())
		{
			_foldings.RemoveFolding(old);
		}

		var section = _foldings.CreateFolding(start, end);

		section.Title = " Вставка · двойной щелчок ";
		section.IsFolded = true;
	}

	/// <summary>
	/// Обновляет подсказку, счётчик символов и режим переноса строк.
	/// </summary>
	private void OnTextChanged(
		object? sender,
		EventArgs e)
	{
		var length = Editor.Document.TextLength;
		var wrap = length < FoldThreshold;

		if (Editor.WordWrap != wrap)
		{
			Editor.WordWrap = wrap;

			Editor.HorizontalScrollBarVisibility = wrap
				? ScrollBarVisibility.Disabled
				: ScrollBarVisibility.Auto;
		}

		Hint.Visibility = length == 0
			? Visibility.Visible
			: Visibility.Collapsed;

		Counter.Text = length == 0
			? "Shift+Enter — новая строка"
			: $"Символов: {length:N0}   ·   Строк: {Editor.LineCount:N0}";
	}

	/// <summary>
	/// Обновляет видимость кнопки раскрытия вставленных фрагментов.
	/// </summary>
	private void OnVisualLinesChanged(
		object? sender,
		EventArgs e)
	{
		ExpandButton.Visibility = _foldings.AllFoldings.Any(
			item => item.IsFolded)
			? Visibility.Visible
			: Visibility.Collapsed;
	}

	/// <summary>
	/// Раскрывает все свёрнутые фрагменты и перемещает курсор
	/// к началу первого из них.
	/// </summary>
	private void OnExpand(
		object sender,
		RoutedEventArgs e)
	{
		var first = _foldings.AllFoldings.FirstOrDefault(
			item => item.IsFolded);

		if (first is not null)
		{
			var offset = first.StartOffset;

			_foldings.Clear();

			Editor.Select(offset, 0);
			Editor.TextArea.Caret.BringCaretToView();
		}

		ExpandButton.Visibility = Visibility.Collapsed;

		Editor.TextArea.Focus();
	}

	/// <summary>
	/// Обрабатывает отправку сообщения по Enter.
	/// Shift+Enter оставляет стандартный перенос строки редактора.
	/// </summary>
	private void OnEditorKeyDown(
		object sender,
		KeyEventArgs e)
	{
		if (e.Key != Key.Enter
			|| Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
		{
			return;
		}

		e.Handled = true;

		if (!e.IsRepeat)
		{
			Send();
		}
	}

	/// <summary>
	/// Обрабатывает нажатие кнопки отправки.
	/// </summary>
	private void OnSend(
		object sender,
		RoutedEventArgs e)
	{
		Send();
	}

	/// <summary>
	/// Передаёт актуальный текст редактора во ViewModel
	/// непосредственно перед отправкой сообщения.
	/// </summary>
	private void Send()
	{
		if (_readingFiles
			|| DataContext is not PromptInputViewModel vm
			|| vm.IsGenerating)
		{
			return;
		}

		// Полную строку получаем только перед отправкой,
		// включая свёрнутые фрагменты.
		vm.PromptText = Editor.Text;

		vm.SendCommand.Execute(null);

		// MainViewModel вызывает ClearInput только после
		// успешной записи сообщения в историю.
		if (string.IsNullOrEmpty(vm.PromptText)
			&& vm.Attachments.Count == 0)
		{
			_foldings.Clear();

			Editor.Text = string.Empty;
		}

		Editor.TextArea.Focus();
	}
	#endregion

	#region Attachments
	/// <summary>
	/// Открывает диалог выбора файлов.
	/// </summary>
	private async void OnAttach(
		object sender,
		RoutedEventArgs e)
	{
		var patterns = string.Join(
			";",
			Extensions.Select(extension => "*" + extension));

		var dialog = new OpenFileDialog
		{
			Title = "Прикрепить файлы",
			Filter = $"Текстовые файлы|{patterns}|Все файлы|*.*",
			Multiselect = true
		};

		if (dialog.ShowDialog(Window.GetWindow(this)) == true)
		{
			await AddFilesAsync(dialog.FileNames);
		}
	}

	/// <summary>
	/// Отображает область перетаскивания файлов.
	/// </summary>
	private void OnDragOver(
		object sender,
		DragEventArgs e)
	{
		var allowed = !_readingFiles
			&& e.Data.GetDataPresent(DataFormats.FileDrop);

		DropOverlay.Visibility = allowed
			? Visibility.Visible
			: Visibility.Collapsed;

		e.Effects = allowed
			? DragDropEffects.Copy
			: DragDropEffects.None;

		e.Handled = true;
	}

	/// <summary>
	/// Скрывает область перетаскивания файлов.
	/// </summary>
	private void OnDragLeave(
		object sender,
		DragEventArgs e)
	{
		DropOverlay.Visibility = Visibility.Collapsed;
	}

	/// <summary>
	/// Обрабатывает перетаскивание файлов в редактор.
	/// </summary>
	private async void OnDropFiles(
		object sender,
		DragEventArgs e)
	{
		DropOverlay.Visibility = Visibility.Collapsed;

		e.Handled = true;

		if (e.Data.GetData(DataFormats.FileDrop) is string[] files)
		{
			await AddFilesAsync(files);
		}
	}

	/// <summary>
	/// Загружает выбранные файлы в фоновом потоке
	/// и добавляет их в текущую коллекцию вложений.
	/// </summary>
	private async Task AddFilesAsync(string[] files)
	{
		if (_readingFiles
			|| DataContext is not PromptInputViewModel vm
			|| Window.GetWindow(this)?.DataContext is not MainViewModel main
			|| main.Sidebar.SelectedChat is not { } chat)
		{
			return;
		}

		_readingFiles = true;

		SendButton.IsEnabled = false;
		AttachButton.IsEnabled = false;
		AttachLabel.Text = "Чтение…";

		string? error = null;

		try
		{
			foreach (var path in files)
			{
				Attachment file;

				try
				{
					file = await Task.Run(
						() => ReadAttachment(path));
				}
				catch (Exception ex) when (
					ex is IOException
					or InvalidDataException
					or UnauthorizedAccessException
					or SecurityException
					or ArgumentException
					or NotSupportedException)
				{
					error ??= $"«{Path.GetFileName(path)}» — {ex.Message}";

					continue;
				}

				if (main.Sidebar.SelectedChat != chat
					|| DataContext != vm)
				{
					return;
				}

				if (!vm.TryAddAttachment(file))
				{
					return;
				}
			}

			if (error is not null
				&& main.Sidebar.SelectedChat == chat
				&& DataContext == vm)
			{
				vm.ReportAttachmentError(error);
			}
		}
		finally
		{
			_readingFiles = false;

			AttachLabel.Text = "Добавить файл";

			SendButton.IsEnabled = true;
			AttachButton.IsEnabled = true;
		}
	}

	/// <summary>
	/// Проверяет формат, размер и считывает содержимое файла.
	/// </summary>
	private static Attachment ReadAttachment(string path)
	{
		if (!Extensions.Contains(
			Path.GetExtension(path),
			StringComparer.OrdinalIgnoreCase))
		{
			throw new InvalidDataException(
				"Формат файла не поддерживается.");
		}

		using var stream = File.OpenRead(path);

		if (stream.Length > MaxFileBytes)
		{
			throw new InvalidDataException(
				"Размер файла превышает 5 МБ.");
		}

		using var reader = new StreamReader(
			stream,
			Encoding.UTF8,
			detectEncodingFromByteOrderMarks: true);

		return new Attachment
		{
			FileName = Path.GetFileName(path),
			Content = reader.ReadToEnd(),
			SizeBytes = stream.Length
		};
	}
	#endregion
}