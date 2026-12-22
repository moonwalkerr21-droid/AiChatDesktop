using AiChatDesktop.Models;
using AiChatDesktop.ViewModels;
using Microsoft.Win32;
using System.IO;
using System.Security;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace AiChatDesktop.Views.Controls;

/// <summary>
/// Логика взаимодействия для PromptInputControl.xaml.
/// Чтение вложений выполняется асинхронно, без блокировки UI-потока.
/// </summary>
public partial class PromptInputControl : UserControl
{
	private const long MaxAttachmentSizeBytes = 5L * 1024 * 1024;
	private const int FileReadBufferSize = 81920;

	private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
	{
		".cs", ".py", ".js", ".json", ".sql", ".txt", ".xaml", ".xml", ".md", ".html", ".css"
	};

	public PromptInputControl()
	{
		InitializeComponent();
	}

	private void OnPreviewDragOver(object sender, DragEventArgs e)
	{
		if (e.Data.GetDataPresent(DataFormats.FileDrop))
		{
			e.Effects = DragDropEffects.Copy;
			DropOverlay.Visibility = Visibility.Visible;
		}
		else
		{
			e.Effects = DragDropEffects.None;
		}

		e.Handled = true;
	}

	private void OnPreviewDragLeave(object sender, DragEventArgs e)
	{
		DropOverlay.Visibility = Visibility.Collapsed;
	}

	private async void OnPreviewDrop(object sender, DragEventArgs e)
	{
		DropOverlay.Visibility = Visibility.Collapsed;

		if (DataContext is not PromptInputViewModel viewModel
			|| e.Data.GetData(DataFormats.FileDrop) is not string[] files)
		{
			return;
		}

		e.Handled = true;
		await AddAttachmentsAsync(viewModel, files);
	}

	/// <summary>
	/// Открывает диалог выбора файлов и асинхронно загружает выбранные файлы.
	/// </summary>
	private async void AttachFile_Click(object sender, RoutedEventArgs e)
	{
		if (DataContext is not PromptInputViewModel viewModel)
		{
			return;
		}

		var dialog = new OpenFileDialog
		{
			Multiselect = true,
			Filter = "Файлы кода|*.cs;*.py;*.js;*.json;*.sql;*.txt;*.xaml;*.xml;*.md;*.html;*.css|Все файлы (*.*)|*.*",
			Title = "Выберите файлы для прикрепления"
		};

		if (dialog.ShowDialog() == true)
		{
			await AddAttachmentsAsync(viewModel, dialog.FileNames);
		}
	}

	private static async Task AddAttachmentsAsync(
		PromptInputViewModel viewModel,
		IEnumerable<string> filePaths)
	{
		foreach (var filePath in filePaths)
		{
			var attachment = await TryCreateAttachmentAsync(filePath, viewModel);
			if (attachment is not null)
			{
				viewModel.AttachFileCommand.Execute(attachment);
			}
		}
	}

	private static async Task<Attachment?> TryCreateAttachmentAsync(
		string filePath,
		PromptInputViewModel viewModel)
	{
		var extension = Path.GetExtension(filePath);
		if (!AllowedExtensions.Contains(extension))
		{
			viewModel.ReportAttachmentError(
				$"Формат файла «{Path.GetFileName(filePath)}» не поддерживается.");
			return null;
		}

		try
		{
			await using var fileStream = new FileStream(
				filePath,
				FileMode.Open,
				FileAccess.Read,
				FileShare.Read,
				FileReadBufferSize,
				FileOptions.Asynchronous | FileOptions.SequentialScan);

			// Проверяем фактический открытый поток, а не FileInfo до открытия:
			// так уменьшается окно между проверкой размера и чтением файла.
			if (fileStream.Length > MaxAttachmentSizeBytes)
			{
				viewModel.ReportAttachmentError(
					$"Файл «{Path.GetFileName(filePath)}» превышает ограничение 5 МБ.");
				return null;
			}

			using var reader = new StreamReader(
				fileStream,
				Encoding.UTF8,
				detectEncodingFromByteOrderMarks: true,
				bufferSize: 1024,
				leaveOpen: true);

			var content = await reader.ReadToEndAsync();

			return new Attachment
			{
				FileName = Path.GetFileName(filePath),
				Content = content,
				SizeBytes = fileStream.Length
			};
		}
		catch (Exception ex) when (
			ex is IOException
			or UnauthorizedAccessException
			or SecurityException
			or ArgumentException
			or NotSupportedException)
		{
			viewModel.ReportAttachmentError(
				$"Не удалось прочитать файл «{Path.GetFileName(filePath)}»: {ex.Message}");
			return null;
		}
	}

	private void PromptTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
	{
		if (e.Key != Key.Enter)
		{
			return;
		}

		if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
		{
			return;
		}

		e.Handled = true;
		if (DataContext is PromptInputViewModel viewModel)
		{
			viewModel.SendCommand.Execute(null);
		}
	}

	private void Attachment_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
	{
		if (sender is FrameworkElement { DataContext: Attachment attachment })
		{
			var mainViewModel = Window.GetWindow(this)?.DataContext as MainViewModel;
			mainViewModel?.OpenAttachmentCommand.Execute(attachment);
			e.Handled = true;
		}
	}
}