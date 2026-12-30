using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AiChatDesktop.Core.Models;
using AiChatDesktop.Services;
using AiChatDesktop.ViewModels;
using ICSharpCode.AvalonEdit.Document;
using ICSharpCode.AvalonEdit.Folding;
using Microsoft.Win32;

namespace AiChatDesktop.Views.Controls
{
	/// <summary>
	/// Редактор пользовательского сообщения с поддержкой вложений.
	/// </summary>
	public partial class PromptInputControl : UserControl
	{
		#region Data
		#region Consts
		private const int FoldThreshold = 12_000;
		#endregion

		#region Fields
		private static readonly string[] _extensions =
		[
			".cs",
			".py",
			".js",
			".json",
			".sql",
			".txt",
			".xaml",
			".xml",
			".md",
			".html",
			".css"
		];

		private readonly FoldingManager _foldings;

		private bool _reading;

		private readonly System.Runtime.CompilerServices.ConditionalWeakTable<Chat, string> _drafts = new();

		private Chat? _activeChat;
		#endregion
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует редактор сообщения.
		/// </summary>
		public PromptInputControl()
		{
			InitializeComponent();

			DataContextChanged += (_, args) =>
			{
				if (args.OldValue is PromptInputViewModel old)
				{
					old.InputCleared -= OnInputCleared;
					old.PropertyChanged -= OnPromptChanged;
				}

				if (args.NewValue is PromptInputViewModel viewModel)
				{
					viewModel.InputCleared += OnInputCleared;
					viewModel.PropertyChanged += OnPromptChanged;
					SwitchDraft(viewModel.CurrentChat);
				}
			};

			Editor.TextArea.ContextMenu =
			(ContextMenu)Resources["PromptMenu"];

			Editor.TextArea.Caret.CaretBrush = Editor.Foreground;

			Editor.Options.AllowScrollBelowDocument = false;
			Editor.Options.EnableHyperlinks = false;
			Editor.Options.EnableEmailHyperlinks = false;
			Editor.Options.CutCopyWholeLine = false;
			Editor.Options.EnableTextDragDrop = false;

			_foldings = FoldingManager.Install(Editor.TextArea);

			Editor.TextArea.TextView.Loaded += AlignHint;
			Editor.TextArea.TextView.SizeChanged += AlignHint;

			Editor.Document.Changed += OnDocumentChanged;

			Editor.TextChanged += OnTextChanged;

			Editor.TextArea.TextView.VisualLinesChanged += (_, _) =>
				ExpandButton.Visibility =
				_foldings.AllFoldings.Any(
					folding => folding.IsFolded)
				? Visibility.Visible
				: Visibility.Collapsed;
		}
		#endregion

		#region Public
		/// <summary>
		/// Добавляет подсказку перед черновиком, оставляя сообщение в редакторе.
		/// </summary>
		/// <param name="prompt">Текст подсказки.</param>
		public void InsertSuggestion(string prompt)
		{
			var prefix = prompt + Environment.NewLine;
			Editor.Document.Insert(0, prefix);
			Editor.CaretOffset = prefix.Length;
			Editor.TextArea.Focus();
			Editor.TextArea.Caret.BringCaretToView();
		}
		#endregion

		#region Private
		private void OnInputClick(
			object sender,
			MouseButtonEventArgs e
		)
		{
			if (ReferenceEquals(e.OriginalSource, sender))
			{
				Editor.TextArea.Focus();

				e.Handled = true;
			}
		}

		/// <summary>
		/// Сворачивает большие вставки текста.
		/// </summary>
		private void OnDocumentChanged(
			object? sender,
			DocumentChangeEventArgs e
		)
		{
			if (e.InsertionLength < FoldThreshold)
			{
				return;
			}

			var start = e.Offset;

			var end = start + e.InsertionLength;

			foreach (var old in _foldings.AllFoldings
				.Where(folding =>
				folding.StartOffset < end
				&& folding.EndOffset > start)
				.ToList())
			{
				_foldings.RemoveFolding(old);
			}

			var section = _foldings.CreateFolding(
				start,
				end);

			section.Title = " Вставка · двойной щелчок ";

			section.IsFolded = true;
		}

		private void OnTextChanged(
			object? sender,
			EventArgs e
		)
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
		}

		private void OnExpand(
			object sender,
			RoutedEventArgs e
		)
		{
			var first = _foldings.AllFoldings
				.FirstOrDefault(folding => folding.IsFolded);

			if (first != null)
			{
				var offset = first.StartOffset;

				_foldings.Clear();

				Editor.Select(offset, 0);

				Editor.TextArea.Caret.BringCaretToView();
			}

			ExpandButton.Visibility = Visibility.Collapsed;

			Editor.TextArea.Focus();
		}

		private void OnEditorKeyDown(
			object sender,
			KeyEventArgs e
		)
		{
			if (e.Key == Key.V
				&& Keyboard.Modifiers == ModifierKeys.Control)
			{
				e.Handled = true;

				if (!e.IsRepeat)
				{
					OnPaste(sender, e);
				}

				return;
			}

			if (e.Key == Key.Enter
				&& !Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
			{
				e.Handled = true;

				if (!e.IsRepeat)
				{
					OnSend(sender, e);
				}
			}
		}

		/// <summary>
		/// Сбрасывает черновик после успешного сохранения.
		/// </summary>
		private void OnInputCleared(
			object? sender,
			EventArgs e
		)
		{
			_foldings.Clear();
			Editor.Text = string.Empty;
			Editor.TextArea.Focus();
		}

		private void OnPromptChanged(
			object? sender,
			System.ComponentModel.PropertyChangedEventArgs e
		)
		{
			if (e.PropertyName == nameof(PromptInputViewModel.CurrentChat)
				&& sender is PromptInputViewModel viewModel)
			{
				SwitchDraft(viewModel.CurrentChat);
			}
		}

		/// <summary>
		/// Переключает черновик редактора при смене чата.
		/// </summary>
		private void SwitchDraft(Chat? chat)
		{
			if (_activeChat == chat)
			{
				return;
			}

			if (_activeChat != null)
			{
				_drafts.AddOrUpdate(_activeChat, Editor.Text);
			}

			_activeChat = chat;
			_foldings.Clear();
			Editor.Text = chat != null && _drafts.TryGetValue(chat, out var text)
				? text
				: string.Empty;
			Editor.CaretOffset = Editor.Document.TextLength;
		}

		private void OnSend(
			object sender,
			RoutedEventArgs e
		)
		{
			if (_reading
				|| DataContext is not PromptInputViewModel viewModel
				|| viewModel.IsGenerating)
			{
				return;
			}

			viewModel.PromptText = Editor.Text;

			viewModel.SendCommand.Execute(null);
		}

		/// <summary>
		/// Выравнивает подсказку относительно начала вводимого текста.
		/// </summary>
		private void AlignHint(
			object sender,
			RoutedEventArgs e
		)
		{
			var view = Editor.TextArea.TextView;

			if (view.IsLoaded)
			{
				var origin = view.TranslatePoint(new Point(), InputSurface);

				Hint.Margin = new Thickness(
					Math.Max(0, origin.X) + 2,
					0,
					0,
					0);
			}
		}

		/// <summary>
		/// Обрабатывает вставку текста, файлов и изображений.
		/// </summary>
		private async void OnPaste(
			object sender,
			RoutedEventArgs e
		)
		{
			await PasteAsync();
		}

		private async Task PasteAsync()
		{
			try
			{
				Editor.TextArea.Focus();

				if (Clipboard.ContainsFileDropList())
				{
					var files = Clipboard.GetFileDropList()
						.Cast<string>()
						.ToArray();

					await AddAsync(files);
				}
				else if (Clipboard.ContainsImage())
				{
					await AddAsync([null]);
				}
				else
				{
					Editor.Paste();
				}
			}
			catch (Exception ex)
			{
				Report(ex);
			}
		}

		/// <summary>
		/// Открывает диалог выбора файлов.
		/// </summary>
		private async void OnAttach(
			object sender,
			RoutedEventArgs e
		)
		{
			try
			{
				await SelectAttachmentsAsync();
			}
			catch (Exception ex)
			{
				Report(ex);
			}
		}

		private async Task SelectAttachmentsAsync()
		{
			var text = string.Join(
				";",
				_extensions.Select(extension => "*" + extension));

			const string photos = "*.png;*.jpg;*.jpeg";

			var dialog = new OpenFileDialog
			{
				Title = "Добавить файлы",

				Filter =
					$"Поддерживаемые файлы|{text};{photos}|" +
					$"Изображения|{photos}|" +
					$"Текст и код|{text}",

				Multiselect = true
			};

			if (dialog.ShowDialog(Window.GetWindow(this)) == true)
			{
				await AddAsync(dialog.FileNames);
			}
		}

		private void OnDragOver(
			object sender,
			DragEventArgs e
		)
		{
			var allowed = !_reading
				&& e.Data.GetDataPresent(
					DataFormats.FileDrop);

			DropOverlay.Visibility = allowed
				? Visibility.Visible
				: Visibility.Collapsed;

			e.Effects = allowed
				? DragDropEffects.Copy
				: DragDropEffects.None;

			e.Handled = true;
		}

		private void OnDragLeave(
			object sender,
			DragEventArgs e
		)
		{
			DropOverlay.Visibility = Visibility.Collapsed;
		}

		private async void OnDropFiles(
			object sender,
			DragEventArgs e
		)
		{
			await DropFilesAsync(e);
		}

		private async Task DropFilesAsync(DragEventArgs e)
		{
			DropOverlay.Visibility = Visibility.Collapsed;

			e.Handled = true;

			try
			{
				if (e.Data.GetData(DataFormats.FileDrop)
					is string[] files)
				{
					await AddAsync(files);
				}
			}
			catch (Exception ex)
			{
				Report(ex);
			}
		}

		/// <summary>
		/// Добавляет подготовленные вложения в текущий чат.
		/// </summary>
		private async Task AddAsync(string?[] files)
		{
			if (_reading
				|| DataContext is not PromptInputViewModel viewModel
				|| Window.GetWindow(this)?.DataContext is not MainViewModel main
				|| main.Sidebar.SelectedChat is not { } chat)
			{
				return;
			}

			bool Current()
			{
				return main.Sidebar.SelectedChat == chat
					&& DataContext == viewModel
					&& IsLoaded;
			}

			_reading = true;

			SendButton.IsEnabled = false;

			AttachButton.IsEnabled = false;

			AttachLabel.Text = "Подготовка…";

			string? error = null;

			try
			{
				foreach (var path in files)
				{
					if (!Current())
					{
						return;
					}

					if (viewModel.Attachments.Count >= 10)
					{
						error = "Можно прикрепить не более 10 файлов.";

						break;
					}

					try
					{
						Attachment file;

						if (path == null
							|| ImageAttachmentService.Supports(path))
						{
							viewModel.CheckVision(chat);

							var task = path == null
								? ImageAttachmentService.FromClipboardAsync()
								: ImageAttachmentService.FromFileAsync(path);

							file = await (task
								?? throw new InvalidDataException(
									"В буфере нет изображения."));
						}
						else
						{
							file = await Task.Run(
								() => ReadText(path));
						}

						if (!Current())
						{
							return;
						}

						if (!viewModel.TryAddAttachment(file))
						{
							error ??= viewModel.ValidationError;
						}
					}
					catch (Exception ex)
					{
						error ??= path == null
							? ex.Message
							: $"«{Path.GetFileName(path)}» — {ex.Message}";
					}
				}

				if (Current())
				{
					viewModel.ValidationError = error;

					Editor.TextArea.Focus();
				}
			}
			finally
			{
				_reading = false;

				AttachLabel.Text = "Добавить файл";

				SendButton.IsEnabled = true;

				AttachButton.IsEnabled = true;
			}
		}

		/// <summary>
		/// Читает текстовый файл.
		/// </summary>
		private static Attachment ReadText(string path)
		{
			if (!_extensions.Contains(
				Path.GetExtension(path),
				StringComparer.OrdinalIgnoreCase))
			{
				throw new InvalidDataException(
					"Формат файла не поддерживается.");
			}

			using (var stream = File.OpenRead(path))
			{
				if (stream.Length > 5L * 1024 * 1024)
				{
					throw new InvalidDataException(
						"Размер файла превышает 5 МБ.");
				}

				using (var reader = new StreamReader(
					stream,
					Encoding.UTF8,
					true))
				{
					return new Attachment
					{
						FileName = Path.GetFileName(path),
						Content = reader.ReadToEnd(),
						SizeBytes = stream.Length
					};
				}
			}
		}

		/// <summary>
		/// Отображает ошибку обработки вложения.
		/// </summary>
		private void Report(Exception ex)
		{
			if (DataContext is PromptInputViewModel viewModel)
			{
				viewModel.ValidationError = ex.Message;
			}
		}
		#endregion
	}
}
