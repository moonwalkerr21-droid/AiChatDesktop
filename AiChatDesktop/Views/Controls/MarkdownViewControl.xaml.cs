using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using AiChatDesktop.Themes;
using Markdig;
using Markdig.Wpf;

namespace AiChatDesktop.Views.Controls
{
	/// <summary>
	/// Элемент отображения Markdown с ограничением частоты обновлений.
	/// </summary>
	public partial class MarkdownViewControl : UserControl
	{
		#region Data
		#region Fields
		private static readonly MarkdownPipeline _pipeline =
			new MarkdownPipelineBuilder()
			.UseSupportedExtensions()
			.UsePipeTables()
			.UseGridTables()
			.UseAutoLinks()
			.UseTaskLists()
			.UseEmphasisExtras()
			.Build();

		private static readonly FontFamily _appFont =
			new("Segoe UI Variable Text, Segoe UI, Inter, Roboto, Arial");

		/// <summary>
		/// Определяет свойство с текстом Markdown.
		/// </summary>
		public static readonly DependencyProperty MarkdownProperty =
			Register(nameof(Markdown), string.Empty);

		/// <summary>
		/// Определяет признак сообщения пользователя.
		/// </summary>
		public static readonly DependencyProperty IsUserProperty =
			Register(nameof(IsUser), false);

		/// <summary>
		/// Определяет признак потокового обновления.
		/// </summary>
		public static readonly DependencyProperty StreamingProperty =
			Register(nameof(Streaming), false);

		private readonly DispatcherTimer _timer;

		private DispatcherOperation? _pending;

		private string? _shown;

		private bool _right;

		private bool _plain;
		#endregion
		#endregion

		#region Properties
		/// <summary>
		/// Исходный Markdown-текст.
		/// </summary>
		public string Markdown
		{
			get => (string)GetValue(MarkdownProperty);
			set => SetValue(MarkdownProperty, value);
		}

		/// <summary>
		/// Признак сообщения пользователя.
		/// </summary>
		public bool IsUser
		{
			get => (bool)GetValue(IsUserProperty);
			set => SetValue(IsUserProperty, value);
		}

		/// <summary>
		/// Признак потокового обновления текста.
		/// </summary>
		public bool Streaming
		{
			get => (bool)GetValue(StreamingProperty);
			set => SetValue(StreamingProperty, value);
		}
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует элемент отображения Markdown.
		/// </summary>
		public MarkdownViewControl()
		{
			InitializeComponent();

			RichBox.IsUndoEnabled = false;

			_timer = new DispatcherTimer(
				DispatcherPriority.Background,
				Dispatcher);

			_timer.Tick += (_, _) => RenderText();

			Loaded += (_, _) => RenderText();

			Unloaded += (_, _) =>
			{
				_timer.Stop();

				_pending?.Abort();

				_pending = null;
			};
		}
		#endregion

		#region Private
		/// <summary>
		/// Регистрирует зависимое свойство контрола.
		/// </summary>
		private static DependencyProperty Register(
			string name,
			object value
		)
		{
			return DependencyProperty.Register(
				name,
				value.GetType(),
				typeof(MarkdownViewControl),
				new PropertyMetadata(
					value,
					(dependencyObject, _) =>
					((MarkdownViewControl)dependencyObject)
					.Schedule()));
		}

		/// <summary>
		/// Планирует обновление документа.
		/// </summary>
		private void Schedule()
		{
			if (!IsLoaded)
			{
				return;
			}

			if (!Streaming || string.IsNullOrEmpty(_shown))
			{
				_pending ??= Dispatcher.InvokeAsync(
					() =>
					{
						_pending = null;

						RenderText();
					},
					DispatcherPriority.DataBind);

				return;
			}

			if (!_timer.IsEnabled)
			{
				_timer.Interval = TimeSpan.FromMilliseconds(
					Markdown?.Length > 4000
					? 300
					: 150);

				_timer.Start();
			}
		}

		/// <summary>
		/// Обновляет содержимое документа.
		/// </summary>
		private void RenderText()
		{
			_timer.Stop();

			if (!IsLoaded)
			{
				return;
			}

			var source = Markdown ?? string.Empty;

			var plain = Streaming && source.Length > 12000;

			if (_shown == source
				&& _right == IsUser
				&& plain == _plain)
			{
				return;
			}

			if (plain
				&& _plain
				&& _shown != null
				&& source.StartsWith(
					_shown,
					StringComparison.Ordinal))
			{
				RichBox.AppendText(source[_shown.Length..]);

				_shown = source;

				return;
			}

			FlowDocument document;

			try
			{
				document = plain
					? new FlowDocument(
						new Paragraph(
							new Run(source)))
					: Markdig.Wpf.Markdown.ToFlowDocument(
						source,
						_pipeline) ?? new FlowDocument();
			}
			catch (Exception)
			{
				document = new FlowDocument(
					new Paragraph(
						new Run(source)));
			}

			document.FontFamily = _appFont;

			document.FontSize = 16;

			document.Foreground = RichBox.Foreground;

			document.PagePadding = new Thickness(0);

			document.PageWidth = double.NaN;

			document.ColumnWidth = double.NaN;

			document.TextAlignment = IsUser
				? TextAlignment.Right
				: TextAlignment.Left;

			MarkdownTheme.Apply(document.Blocks);

			RichBox.Document = document;

			_right = IsUser;

			_shown = source;

			_plain = plain;

			UpdateWidth(source);
		}

		/// <summary>
		/// Определяет необходимую ширину сообщения пользователя.
		/// </summary>
		private void UpdateWidth(string source)
		{
			RichBox.ClearValue(WidthProperty);

			RichBox.MaxWidth = IsUser
				? 868
				: double.PositiveInfinity;

			if (!IsUser || source.Length > 1500)
			{
				return;
			}

			var sample = source
				.Replace("**", string.Empty)
				.Replace("__", string.Empty)
				.Replace("`", string.Empty)
				.TrimEnd();

			if (sample.Length == 0)
			{
				return;
			}

			var text = new FormattedText(
				sample,
				CultureInfo.CurrentCulture,
				FlowDirection.LeftToRight,
				new Typeface(
					_appFont,
					FontStyles.Normal,
					FontWeights.Normal,
					FontStretches.Normal),
				16,
				Brushes.White,
				VisualTreeHelper.GetDpi(this).PixelsPerDip)
			{
				MaxTextWidth = 868
			};

			RichBox.MaxWidth = Math.Min(
				868,
				Math.Ceiling(text.WidthIncludingTrailingWhitespace)
				+ 32);
		}
		#endregion
	}
}
