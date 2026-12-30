using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace AiChatDesktop.Views.Controls;

/// <summary>
/// Оформление Markdown-документов в соответствии с темой приложения.
/// </summary>
internal static class MarkdownTheme
{
	#region Data
	private static readonly FontFamily CodeFont =
		new("Cascadia Mono, Consolas, monospace");

	private static readonly Brush Text =
		ColorBrush(226, 228, 233);

	private static readonly Brush Code =
		ColorBrush(212, 212, 212);

	private static readonly Brush Background =
		ColorBrush(26, 28, 32);

	private static readonly Brush GridLine =
		ColorBrush(58, 63, 71);

	private static readonly Brush Header =
		ColorBrush(37, 40, 48);

	private static readonly Brush Even =
		ColorBrush(27, 30, 36);

	private static readonly Brush Odd =
		ColorBrush(22, 24, 29);
	#endregion

	#region Public
	/// <summary>
	/// Применяет оформление к коллекции блоков документа.
	/// </summary>
	public static void Apply(BlockCollection blocks)
	{
		foreach (var block in blocks)
		{
			switch (block)
			{
				case Paragraph paragraph:
					paragraph.Margin = new Thickness(
						0,
						0,
						0,
						paragraph.Margin.Bottom);

					paragraph.Foreground = Text;

					paragraph.LineHeight = 24;

					if (IsCode(paragraph)
						&& paragraph.FontSize < 17)
					{
						paragraph.Foreground = Code;

						paragraph.Background = Background;

						paragraph.FontFamily = CodeFont;

						paragraph.Padding = new Thickness(12);

						paragraph.LineHeight = 22;
					}

					if (paragraph.BorderThickness.Left > 0
						&& paragraph.BorderThickness.Right == 0)
					{
						paragraph.BorderBrush =
							ColorBrush(255, 107, 0);

						paragraph.Foreground =
							ColorBrush(138, 143, 152);
					}

					Inlines(paragraph.Inlines);

					break;

				case Section section:
					Apply(section.Blocks);

					break;

				case List list:
					foreach (var item in list.ListItems)
					{
						Apply(item.Blocks);
					}

					break;

				case Table table:
					StyleTable(table);

					break;

				case BlockUIContainer
				{
					Child: TextBlock label
				}:
					label.Foreground = Text;

					break;
			}
		}
	}
	#endregion

	#region Private
	/// <summary>
	/// Создаёт неизменяемую кисть.
	/// </summary>
	private static Brush ColorBrush(
		byte r,
		byte g,
		byte b)
	{
		var brush = new SolidColorBrush(
			Color.FromRgb(r, g, b));

		brush.Freeze();

		return brush;
	}

	/// <summary>
	/// Определяет принадлежность элемента к коду.
	/// </summary>
	private static bool IsCode(TextElement element)
	{
		var name = element.FontFamily.Source;

		return element.Background != null
			   || name.Contains(
				   "Consolas",
				   StringComparison.OrdinalIgnoreCase)
			   || name.Contains(
				   "Cascadia",
				   StringComparison.OrdinalIgnoreCase)
			   || name.Contains(
				   "Courier",
				   StringComparison.OrdinalIgnoreCase)
			   || name.Contains(
				   "Mono",
				   StringComparison.OrdinalIgnoreCase);
	}

	/// <summary>
	/// Применяет оформление к строковым элементам документа.
	/// </summary>
	private static void Inlines(InlineCollection items)
	{
		foreach (var item in items)
		{
			switch (item)
			{
				case Hyperlink link:
					link.Foreground = ColorBrush(
						0,
						240,
						255);

					break;

				case Span span:
					Inlines(span.Inlines);

					break;

				case Run run when IsCode(run):
					run.Background = Background;

					run.Foreground = Code;

					run.FontFamily = CodeFont;

					break;

				case Run run:
					run.Foreground = run.Parent is TextElement parent
						? parent.Foreground
						: Text;

					break;
			}
		}
	}

	/// <summary>
	/// Применяет оформление к таблице.
	/// </summary>
	private static void StyleTable(Table table)
	{
		table.BorderBrush = GridLine;

		table.BorderThickness = new Thickness(1);

		table.CellSpacing = 0;

		table.Margin = new Thickness(
			0,
			8,
			0,
			8);

		var index = 0;

		foreach (var group in table.RowGroups)
		{
			foreach (var row in group.Rows)
			{
				var header = index == 0;

				row.Background = header
					? Header
					: index % 2 == 1
						? Even
						: Odd;

				row.FontWeight = header
					? FontWeights.Bold
					: FontWeights.Normal;

				foreach (var cell in row.Cells)
				{
					cell.BorderBrush = GridLine;

					cell.BorderThickness = new Thickness(1);

					cell.Padding = new Thickness(
						10,
						6,
						10,
						6);

					Apply(cell.Blocks);

					foreach (var paragraph in cell.Blocks
						.OfType<Paragraph>())
					{
						paragraph.Margin = new Thickness(0);

						paragraph.LineHeight = 22;
					}
				}

				index++;
			}
		}
	}
	#endregion
}