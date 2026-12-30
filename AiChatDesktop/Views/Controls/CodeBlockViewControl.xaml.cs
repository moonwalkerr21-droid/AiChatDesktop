using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using AiChatDesktop.Themes;
using ICSharpCode.AvalonEdit;

namespace AiChatDesktop.Views.Controls
{
	/// <summary>
	/// Блок кода с отложенным созданием редактора AvalonEdit.
	/// </summary>
	public partial class CodeBlockViewControl : UserControl
	{
		#region Data
		#region Fields
		private TextEditor? _editor;

		private DispatcherOperation? _pending;

		private string? _code;

		private string? _language;

		/// <summary>
		/// Определяет свойство с исходным кодом.
		/// </summary>
		public static readonly DependencyProperty CodeProperty =
			DependencyProperty.Register(
				nameof(Code),
				typeof(string),
				typeof(CodeBlockViewControl),
				new PropertyMetadata(
					string.Empty,
					Changed));

		/// <summary>
		/// Определяет свойство языка для подсветки синтаксиса.
		/// </summary>
		public static readonly DependencyProperty CodeLanguageProperty =
			DependencyProperty.Register(
				nameof(CodeLanguage),
				typeof(string),
				typeof(CodeBlockViewControl),
				new PropertyMetadata(
					string.Empty,
					Changed));
		#endregion
		#endregion

		#region Properties
		/// <summary>
		/// Исходный код.
		/// </summary>
		public string Code
		{
			get => (string)GetValue(CodeProperty);
			set => SetValue(CodeProperty, value);
		}

		/// <summary>
		/// Язык программирования.
		/// </summary>
		public string CodeLanguage
		{
			get => (string)GetValue(CodeLanguageProperty);
			set => SetValue(CodeLanguageProperty, value);
		}
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует элемент отображения кода.
		/// </summary>
		public CodeBlockViewControl()
		{
			InitializeComponent();

			Loaded += (_, _) => Schedule();

			Unloaded += (_, _) =>
			{
				_pending?.Abort();

				_pending = null;

				EditorContainer.Child = null;

				_editor = null;

				_code = null;

				_language = null;
			};
		}
		#endregion

		#region Private
		/// <summary>
		/// Обрабатывает изменение содержимого блока.
		/// </summary>
		private static void Changed(
			DependencyObject sender,
			DependencyPropertyChangedEventArgs e
		)
		{
			var view = (CodeBlockViewControl)sender;

			if (e.Property == CodeProperty)
			{
				var code = e.NewValue as string ?? string.Empty;

				var lines = code.AsSpan().Count('\n') + 1;

				view.Height = Math.Clamp(
					lines * 19.0 + 16,
					36,
					420);

				if (view._editor != null)
				{
					view._editor.Visibility = Visibility.Hidden;
				}
			}

			view.Schedule();
		}

		/// <summary>
		/// Планирует обновление редактора.
		/// </summary>
		private void Schedule()
		{
			if (!IsLoaded || _pending != null)
			{
				return;
			}

			_pending = Dispatcher.InvokeAsync(
				Refresh,
				DispatcherPriority.Background);
		}

		/// <summary>
		/// Создаёт или обновляет редактор кода.
		/// </summary>
		private void Refresh()
		{
			_pending = null;

			if (!IsLoaded)
			{
				return;
			}

			if (_editor == null)
			{
				_editor = new TextEditor
				{
					IsReadOnly = true,

					FontFamily = (FontFamily)FindResource(
						"CodeFontFamily"),

					FontSize = 14,

					Background = Brushes.Transparent,

					Foreground = new SolidColorBrush(
						Color.FromRgb(212, 212, 212)),

					HorizontalScrollBarVisibility =
						ScrollBarVisibility.Auto,

					VerticalScrollBarVisibility =
						ScrollBarVisibility.Auto,

					Padding = new Thickness(0),

					BorderThickness = new Thickness(0)
				};

				EditorContainer.Child = _editor;
			}

			var code = Code ?? string.Empty;

			if (_code != code)
			{
				_editor.Text = code;

				_editor.ScrollToHome();

				_code = code;
			}

			if (_language != CodeLanguage)
			{
				AvalonEditDarkTheme.Apply(
					_editor,
					CodeLanguage);

				_language = CodeLanguage;
			}

			_editor.Visibility = Visibility.Visible;
		}
		#endregion
	}
}
