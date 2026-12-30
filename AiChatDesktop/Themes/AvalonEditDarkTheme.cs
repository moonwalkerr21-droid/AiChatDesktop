using System.Windows.Media;
using ICSharpCode.AvalonEdit.Highlighting;

namespace AiChatDesktop.Themes
{
	/// <summary>
	/// Применяет тёмную цветовую схему к подсветке синтаксиса AvalonEdit.
	/// </summary>
	public static class AvalonEditDarkTheme
	{
		#region Public
		/// <summary>
		/// Устанавливает подсветку синтаксиса по языку и перекрашивает цвета под тёмный фон.
		/// </summary>
		/// <param name="editor">Редактор AvalonEdit.</param>
		/// <param name="language">Идентификатор языка.</param>
		public static void Apply(
			ICSharpCode.AvalonEdit.TextEditor editor,
			string? language
		)
		{
			var definition = ResolveDefinition(language);
			if (definition == null)
			{
				editor.SyntaxHighlighting = null;
				return;
			}

			var visited = new HashSet<HighlightingRuleSet>();
			RecolorRuleSet(definition.MainRuleSet, visited);

			editor.SyntaxHighlighting = definition;
		}
		#endregion

		#region Private
		private static IHighlightingDefinition? ResolveDefinition(string? language)
		{
			if (string.IsNullOrWhiteSpace(language))
			{
				return null;
			}

			var normalized = language.Trim().ToLowerInvariant();
			var name = normalized switch
			{
				"cs" or "csharp" or "c#" => "C#",
				"js" or "javascript" => "JavaScript",
				"ts" or "typescript" => "JavaScript",
				"py" or "python" => "Python",
				"json" => "Json",
				"xml" or "xaml" => "XML",
				"html" => "HTML",
				"css" => "CSS",
				"sql" => "TSQL",
				"sh" or "bash" or "shell" => "Bash",
				"ps1" or "powershell" => "PowerShell",
				"md" or "markdown" => "MarkDown",
				"cpp" or "c++" or "c" or "h" or "hpp" => "C++",
				"java" => "Java",
				"php" => "PHP",
				"rb" or "ruby" => "Ruby",
				"go" or "golang" => "Go",
				"rust" or "rs" => "Rust",
				_ => null
			};

			if (name != null)
			{
				var byName = HighlightingManager.Instance.GetDefinition(name);
				if (byName != null)
				{
					return byName;
				}
			}

			return HighlightingManager.Instance.GetDefinitionByExtension("." + normalized);
		}

		private static void RecolorRuleSet(
			HighlightingRuleSet? ruleSet,
			HashSet<HighlightingRuleSet> visited
		)
		{
			if (ruleSet == null || !visited.Add(ruleSet))
			{
				return;
			}

			foreach (var rule in ruleSet.Rules)
			{
				RecolorColor(rule.Color);
			}

			foreach (var span in ruleSet.Spans)
			{
				RecolorColor(span.SpanColor);
				RecolorColor(span.StartColor);
				RecolorColor(span.EndColor);
			}
		}

		private static void RecolorColor(HighlightingColor? color)
		{
			if (color == null)
			{
				return;
			}

			if (color.Foreground is SimpleHighlightingBrush simpleBrush)
			{
				var original = simpleBrush.GetColor(null);
				if (original.HasValue)
				{
					var mapped = MapToDark(original.Value);
					if (mapped != original.Value)
					{
						color.Foreground = new SimpleHighlightingBrush(mapped);
					}
				}
			}

			if (color.Background is SimpleHighlightingBrush bgBrush)
			{
				var originalBg = bgBrush.GetColor(null);
				if (originalBg.HasValue)
				{
					var bg = originalBg.Value;
					if (bg.A > 0 && GetBrightness(bg) > 0.6)
					{
						color.Background = new SimpleHighlightingBrush(Color.FromRgb(0x2B, 0x2F, 0x36));
					}
				}
			}
		}

		private static Color MapToDark(Color c)
		{
			if (c.R == 0x00 && c.G == 0x00 && c.B == 0xFF)
			{
				return Color.FromRgb(0x56, 0x9C, 0xD6);
			}

			if (c.R == 0x2B && c.G == 0x91 && c.B == 0xAF)
			{
				return Color.FromRgb(0x4E, 0xC9, 0xB0);
			}

			if (c.R == 0x00 && c.G == 0x80 && c.B == 0x00)
			{
				return Color.FromRgb(0x6A, 0x99, 0x55);
			}

			if ((c.R == 0xA3 && c.G == 0x15 && c.B == 0x15)
				|| (c.R == 0x80 && c.G == 0x00 && c.B == 0x00))
			{
				return Color.FromRgb(0xCE, 0x91, 0x78);
			}

			if (c.R == 0x80 && c.G == 0x00 && c.B == 0x80)
			{
				return Color.FromRgb(0xC5, 0x86, 0xC0);
			}

			if (c.R == 0x80 && c.G == 0x80 && c.B == 0x00)
			{
				return Color.FromRgb(0xDC, 0xDC, 0xAA);
			}

			if (c.R == 0x80 && c.G == 0x80 && c.B == 0x80)
			{
				return Color.FromRgb(0x9B, 0x9B, 0x9B);
			}

			if (c.R == 0xFF && c.G == 0x00 && c.B == 0x00)
			{
				return Color.FromRgb(0xF4, 0x87, 0x71);
			}

			var brightness = GetBrightness(c);
			if (brightness < 0.45)
			{
				var hsv = ToHsv(c);
				hsv.S = Math.Min(hsv.S, 0.55);
				hsv.V = 0.82;
				return FromHsv(hsv.H, hsv.S, hsv.V);
			}

			return c;
		}

		private static double GetBrightness(Color c)
		{
			return (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
		}

		private static Hsv ToHsv(Color c)
		{
			double r = c.R / 255.0;
			double g = c.G / 255.0;
			double b = c.B / 255.0;

			double max = Math.Max(r, Math.Max(g, b));
			double min = Math.Min(r, Math.Min(g, b));
			double delta = max - min;

			double h = 0;
			if (delta > 0)
			{
				if (max == r)
				{
					h = 60 * (((g - b) / delta) % 6);
				}
				else if (max == g)
				{
					h = 60 * ((b - r) / delta + 2);
				}
				else
				{
					h = 60 * ((r - g) / delta + 4);
				}
			}

			if (h < 0)
			{
				h += 360;
			}

			double s = max == 0 ? 0 : delta / max;
			return new Hsv(h, s, max);
		}

		private static Color FromHsv(
			double h,
			double s,
			double v
		)
		{
			double c = v * s;
			double x = c * (1 - Math.Abs((h / 60) % 2 - 1));
			double m = v - c;

			double r = 0;
			double g = 0;
			double b = 0;

			if (h < 60)
			{
				r = c;
				g = x;
			}
			else if (h < 120)
			{
				r = x;
				g = c;
			}
			else if (h < 180)
			{
				g = c;
				b = x;
			}
			else if (h < 240)
			{
				g = x;
				b = c;
			}
			else if (h < 300)
			{
				r = x;
				b = c;
			}
			else
			{
				r = c;
				b = x;
			}

			return Color.FromRgb(
				(byte)((r + m) * 255),
				(byte)((g + m) * 255),
				(byte)((b + m) * 255));
		}
		#endregion
	}
}
