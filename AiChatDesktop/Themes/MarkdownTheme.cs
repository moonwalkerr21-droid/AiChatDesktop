using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace AiChatDesktop.Themes
{
	/// <summary>
	/// Оформление Markdown-документов в соответствии с темой приложения.
	/// </summary>
	internal static class MarkdownTheme
	{
		#region Data
		#region Fields
		private static readonly FontFamily _codeFont =
			new("Cascadia Mono, Consolas, monospace");

		private static readonly Brush _text =
			ColorBrush(237, 236, 243);

		private static readonly Brush _code =
			ColorBrush(212, 212, 212);

		private static readonly Brush _background =
			ColorBrush(29, 29, 38);

		private static readonly Brush _gridLine =
			ColorBrush(65, 64, 78);

		private static readonly Brush _header =
			ColorBrush(42, 41, 54);

		private static readonly Brush _even =
			ColorBrush(32, 32, 40);

		private static readonly Brush _odd =
			ColorBrush(23, 23, 30);
		#endregion
		#endregion

		#region Public
		/// <summary>
		/// Применяет оформление к коллекции блоков документа.
		/// </summary>
		/// <param name="blocks">Блоки документа.</param>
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

					paragraph.Foreground = _text;

					paragraph.LineHeight = 24;

					if (IsCode(paragraph)
						&& paragraph.FontSize < 17)
					{
						paragraph.Foreground = _code;

						paragraph.Background = _background;

						paragraph.FontFamily = _codeFont;

						paragraph.Padding = new Thickness(12);

						paragraph.LineHeight = 22;
						}

					if (paragraph.BorderThickness.Left > 0
						&& paragraph.BorderThickness.Right == 0)
					{
						paragraph.BorderBrush =
							ColorBrush(255, 154, 96);

						paragraph.Foreground =
							ColorBrush(178, 176, 190);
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
						label.Foreground = _text;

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
			byte b
		)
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
					link.Foreground = ColorBrush(191, 169, 255);

					break;

				case Span span:
					Inlines(span.Inlines);

					break;

				case Run run when IsCode(run):
					run.Background = _background;

					run.Foreground = _code;

					run.FontFamily = _codeFont;

					break;

				case Run run:
					run.Foreground = run.Parent is TextElement parent
						? parent.Foreground
						: _text;

					break;
				}
			}
		}

		/// <summary>
		/// Применяет оформление к таблице.
		/// </summary>
		private static void StyleTable(Table table)
		{
			table.BorderBrush = _gridLine;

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
						? _header
						: index % 2 == 1
						? _even
						: _odd;

					row.FontWeight = header
						? FontWeights.Bold
						: FontWeights.Normal;

					foreach (var cell in row.Cells)
					{
						cell.BorderBrush = _gridLine;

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
}
