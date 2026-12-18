using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Markdig;
using Markdig.Wpf;

namespace AiChatDesktop.Views.Controls;

/// <summary>
/// Контрол для отображения markdown-текста с возможностью выделения и копирования.
/// Рендерит документ через Markdig.Wpf и постобрабатывает цвета под тёмную тему.
/// </summary>
public partial class MarkdownViewControl : UserControl
{
	/// <summary>
	/// Свойство с исходным markdown-текстом.
	/// </summary>
	public static readonly DependencyProperty MarkdownProperty =
		DependencyProperty.Register(
			nameof(Markdown),
			typeof(string),
			typeof(MarkdownViewControl),
			new PropertyMetadata(string.Empty, OnMarkdownChanged));

	/// <summary>
	/// Признак того, что это сообщение пользователя.
	/// </summary>
	public static readonly DependencyProperty IsUserProperty =
		DependencyProperty.Register(
			nameof(IsUser),
			typeof(bool),
			typeof(MarkdownViewControl),
			new PropertyMetadata(false, OnMarkdownChanged));

	private const double FontSizeForMeasure = 16.0;
	private const double MaxContentWidth = 868.0;
	private const double ExtraWidthForGlyphs = 32.0;

	private static readonly Brush TextBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE4, 0xE9));
	private static readonly Brush CodeTextBrush = new SolidColorBrush(Color.FromRgb(0xD4, 0xD4, 0xD4));
	private static readonly Brush CodeBackgroundBrush = new SolidColorBrush(Color.FromRgb(0x1A, 0x1C, 0x20));
	private static readonly Brush LinkBrush = new SolidColorBrush(Color.FromRgb(0x00, 0xF0, 0xFF));
	private static readonly Brush QuoteBorderBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0x6B, 0x00));
	private static readonly Brush QuoteTextBrush = new SolidColorBrush(Color.FromRgb(0x8A, 0x8F, 0x98));
	private static readonly Brush BorderBrush = new SolidColorBrush(Color.FromRgb(0x3A, 0x3F, 0x47));
	private static readonly Brush TableHeaderBrush = new SolidColorBrush(Color.FromRgb(0x25, 0x28, 0x30));
	private static readonly Brush TableRowEvenBrush = new SolidColorBrush(Color.FromRgb(0x1B, 0x1E, 0x24));
	private static readonly Brush TableRowOddBrush = new SolidColorBrush(Color.FromRgb(0x16, 0x18, 0x1D));

	private static readonly FontFamily AppFontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI, Inter, Roboto, Arial");
	private static readonly FontFamily CodeFontFamily = new FontFamily("Cascadia Mono, Consolas, monospace");

	private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
		.UseSupportedExtensions()
		.UsePipeTables()
		.UseGridTables()
		.UseAutoLinks()
		.UseTaskLists()
		.UseEmphasisExtras()
		.Build();

	/// <summary>
	/// Исходный markdown-текст.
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
	/// Инициализирует контрол.
	/// </summary>
	public MarkdownViewControl()
	{
		InitializeComponent();
		Loaded += (_, _) => UpdateSize();
	}

	private static void OnMarkdownChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		((MarkdownViewControl)d).RenderDocument();
	}

	/// <summary>
	/// Рендерит markdown в FlowDocument и применяет тёмную тему.
	/// </summary>
	private void RenderDocument()
	{
		var source = Markdown ?? string.Empty;

		FlowDocument document;
		try
		{
			document = Markdig.Wpf.Markdown.ToFlowDocument(source, Pipeline) ?? new FlowDocument();
		}
		catch
		{
			document = new FlowDocument(new Paragraph(new Run(source)));
		}

		document.FontFamily = AppFontFamily;
		document.FontSize = 16;
		document.Foreground = TextBrush;
		document.PagePadding = new Thickness(0);
		document.PageWidth = double.NaN;
		document.ColumnWidth = double.NaN;
		document.TextAlignment = IsUser ? TextAlignment.Right : TextAlignment.Left;

		ApplyDarkTheme(document);

		RichBox.Document = document;
		UpdateSize();
	}

	/// <summary>
	/// Обходит документ и проставляет цвета и отступы под тёмную тему.
	/// </summary>
	private static void ApplyDarkTheme(FlowDocument document)
	{
		document.Foreground = TextBrush;

		foreach (var block in document.Blocks.ToList())
		{
			ApplyBlock(block);
		}
	}

	private static void ApplyBlock(Block block)
	{
		switch (block)
		{
			case Paragraph p:
				ApplyParagraph(p);
				ApplyInlines(p.Inlines, insideLink: false);
				break;

			case List list:
				foreach (var item in list.ListItems)
				{
					foreach (var b in item.Blocks.ToList())
					{
						ApplyBlock(b);
					}
				}
				break;

			case Table table:
				ApplyTable(table);
				break;

			case BlockUIContainer container:
				if (container.Child is TextBlock tb)
				{
					tb.Foreground = TextBrush;
				}
				break;
		}
	}

	private static void ApplyParagraph(Paragraph p)
	{
		bool isCodeBlock = p.Background != null || IsCodeFont(p.FontFamily);

		var bottomMargin = p.Margin.Bottom;
		p.Margin = new Thickness(0, 0, 0, bottomMargin);

		if (isCodeBlock && p.FontSize < 17)
		{
			p.Background = CodeBackgroundBrush;
			p.Foreground = CodeTextBrush;
			if (!IsCodeFont(p.FontFamily))
			{
				p.FontFamily = CodeFontFamily;
			}
			p.Padding = new Thickness(12);
			p.LineHeight = 22;
		}
		else
		{
			p.Foreground = TextBrush;
			p.LineHeight = 24;
		}

		if (p.BorderThickness.Left > 0 && p.BorderThickness.Right == 0)
		{
			p.BorderBrush = QuoteBorderBrush;
			p.Foreground = QuoteTextBrush;
		}
	}

	private static void ApplyInlines(InlineCollection inlines, bool insideLink)
	{
		foreach (var inline in inlines)
		{
			switch (inline)
			{
				case Run run:
					if (insideLink)
					{
						break;
					}

					bool isCode = run.Background != null || IsCodeFont(run.FontFamily);
					if (isCode)
					{
						run.Background = CodeBackgroundBrush;
						run.Foreground = CodeTextBrush;
						if (!IsCodeFont(run.FontFamily))
						{
							run.FontFamily = CodeFontFamily;
						}
					}
					else
					{
						run.Foreground = TextBrush;
					}
					break;

				case Hyperlink link:
					link.Foreground = LinkBrush;
					ApplyInlines(link.Inlines, insideLink: true);
					break;

				case Span span:
					ApplyInlines(span.Inlines, insideLink);
					break;
			}
		}
	}

	/// <summary>
	/// Оформляет таблицу: рамки ячеек, отступы, шапка и чередование фона строк.
	/// </summary>
	private static void ApplyTable(Table table)
	{
		table.BorderBrush = BorderBrush;
		table.BorderThickness = new Thickness(1);
		table.CellSpacing = 0;
		table.Margin = new Thickness(0, 8, 0, 8);

		int rowGroupIndex = 0;
		foreach (var rowGroup in table.RowGroups)
		{
			bool isHeader = rowGroupIndex == 0;
			if (isHeader)
			{
				rowGroup.Background = TableHeaderBrush;
				rowGroup.FontWeight = FontWeights.Bold;
			}

			int rowIndex = 0;
			foreach (var row in rowGroup.Rows)
			{
				if (!isHeader)
				{
					row.Background = rowIndex % 2 == 0 ? TableRowEvenBrush : TableRowOddBrush;
				}

				foreach (var cell in row.Cells)
				{
					cell.BorderBrush = BorderBrush;
					cell.BorderThickness = new Thickness(1);
					cell.Padding = new Thickness(10, 6, 10, 6);

					foreach (var b in cell.Blocks.ToList())
					{
						if (b is Paragraph cp)
						{
							cp.Margin = new Thickness(0);
							cp.LineHeight = 22;
							cp.Foreground = isHeader ? Brushes.White : TextBrush;
							ApplyInlines(cp.Inlines, insideLink: false);
						}
						else
						{
							ApplyBlock(b);
						}
					}
				}

				rowIndex++;
			}

			rowGroupIndex++;
		}
	}

	private static bool IsCodeFont(FontFamily? family)
	{
		if (family == null)
		{
			return false;
		}

		var name = family.Source ?? string.Empty;
		return name.IndexOf("Consolas", StringComparison.OrdinalIgnoreCase) >= 0
			|| name.IndexOf("Cascadia", StringComparison.OrdinalIgnoreCase) >= 0
			|| name.IndexOf("Courier", StringComparison.OrdinalIgnoreCase) >= 0
			|| name.IndexOf("Mono", StringComparison.OrdinalIgnoreCase) >= 0;
	}

	/// <summary>
	/// Подгоняет ширину RichTextBox под содержимое для сообщений пользователя.
	/// Для ответов ассистента ширина не задаётся — они растягиваются на всю доступную.
	/// </summary>
	private void UpdateSize()
	{
		if (!IsUser)
		{
			RichBox.ClearValue(WidthProperty);
			return;
		}

		var plain = StripMarkdown(Markdown ?? string.Empty).TrimEnd();
		if (string.IsNullOrEmpty(plain))
		{
			RichBox.Width = 0;
			return;
		}

		var typeface = new Typeface(
			AppFontFamily,
			FontStyles.Normal,
			FontWeights.Normal,
			FontStretches.Normal);

		double pixelsPerDip = 1.0;
		var source = PresentationSource.FromVisual(this);
		if (source?.CompositionTarget != null)
		{
			pixelsPerDip = source.CompositionTarget.TransformToDevice.M11;
		}

		var formatted = new FormattedText(
			plain,
			CultureInfo.CurrentCulture,
			FlowDirection.LeftToRight,
			typeface,
			FontSizeForMeasure,
			Brushes.White,
			pixelsPerDip)
		{
			MaxTextWidth = MaxContentWidth
		};

		var measured = Math.Ceiling(formatted.WidthIncludingTrailingWhitespace) + ExtraWidthForGlyphs;
		RichBox.Width = Math.Min(MaxContentWidth, measured);
	}

	private static string StripMarkdown(string input)
	{
		return input
			.Replace("**", string.Empty)
			.Replace("__", string.Empty)
			.Replace("`", string.Empty)
			.Replace("*", string.Empty)
			.Replace("#", string.Empty);
	}
}