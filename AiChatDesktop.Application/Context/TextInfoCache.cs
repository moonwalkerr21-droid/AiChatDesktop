using System.Runtime.CompilerServices;
using System.Text;

namespace AiChatDesktop.Application.Context
{
	/// <summary>
	/// Кеширует оценки токенов и выдержки по ссылке на текст.
	/// </summary>
	public sealed class TextInfoCache
	{
		#region Data
		#region Fields
		private static readonly ConditionalWeakTable<string, TextInfoCache> _cache = new();

		private readonly Lazy<string> _excerpt;

		private readonly Lazy<int> _tokens;
		#endregion
		#endregion

		#region .ctor
		private TextInfoCache(string text)
		{
			_tokens = new Lazy<int>(() => (Encoding.UTF8.GetByteCount(text) + 2) / 3);
			_excerpt = new Lazy<string>(() => Extract(text));
		}
		#endregion

		#region Public
		/// <summary>
		/// Приблизительно оценивает стоимость текста по длине UTF-8.
		/// </summary>
		/// <param name="text">Исходный текст.</param>
		public static int Estimate(string? text) => string.IsNullOrEmpty(text) ? 0 : Get(text)._tokens.Value;

		/// <summary>
		/// Возвращает начало и конец исходного сообщения.
		/// </summary>
		/// <param name="text">Исходный текст.</param>
		public static string Excerpt(string text) => Get(text)._excerpt.Value;
		#endregion

		#region Private
		private static TextInfoCache Get(string value) =>
			_cache.GetValue(value, static s => new TextInfoCache(s));

		private static string Extract(string text)
		{
			var clean = text.Trim();
			if (clean.Length > 240)
			{
				var end = char.IsHighSurrogate(clean[149]) ? 149 : 150;
				var start = clean.Length - 80;
				if (char.IsLowSurrogate(clean[start]))
				{
					start++;
				}

				clean = clean[..end] + " … " + clean[start..];
			}

			return clean.ReplaceLineEndings(" ");
		}
		#endregion
	}
}
