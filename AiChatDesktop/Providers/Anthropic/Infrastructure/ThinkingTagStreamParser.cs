using AiChatDesktop.Models;
using System.Text;

namespace AiChatDesktop.Providers.Anthropic.Infrastructure;

/// <summary>
/// Инкрементально разделяет обычный текст и legacy-фрагменты
/// &lt;thinking&gt;...&lt;/thinking&gt;, даже если маркеры разбиты между SSE-чанками.
/// Основные thinking-блоки Anthropic API обрабатываются отдельно через thinking_delta.
/// </summary>
internal sealed class ThinkingTagStreamParser
{
	private const string OpenTag = "<thinking>";
	private const string CloseTag = "</thinking>";

	private readonly StringBuilder _buffer = new();
	private bool _insideThinking;

	public IReadOnlyList<StreamChunk> Append(string text)
	{
		if (!string.IsNullOrEmpty(text))
		{
			_buffer.Append(text);
		}

		return Process(flush: false);
	}

	/// <summary>
	/// Выдаёт остаток буфера в конце потока, чтобы не потерять
	/// неполный маркер или последний фрагмент текста.
	/// </summary>
	public IReadOnlyList<StreamChunk> Complete() => Process(flush: true);

	private IReadOnlyList<StreamChunk> Process(bool flush)
	{
		var chunks = new List<StreamChunk>();

		while (_buffer.Length > 0)
		{
			var marker = _insideThinking ? CloseTag : OpenTag;
			var bufferedText = _buffer.ToString();
			var markerIndex = bufferedText.IndexOf(marker, StringComparison.OrdinalIgnoreCase);

			if (markerIndex >= 0)
			{
				Emit(chunks, bufferedText[..markerIndex], _insideThinking);
				_buffer.Remove(0, markerIndex + marker.Length);
				_insideThinking = !_insideThinking;
				continue;
			}

			if (flush)
			{
				Emit(chunks, bufferedText, _insideThinking);
				_buffer.Clear();
				break;
			}

			var possibleMarkerSuffixLength = FindPossibleMarkerSuffixLength(bufferedText, marker);
			var safeLength = bufferedText.Length - possibleMarkerSuffixLength;

			if (safeLength > 0)
			{
				Emit(chunks, bufferedText[..safeLength], _insideThinking);
				_buffer.Remove(0, safeLength);
			}

			break;
		}

		return chunks;
	}

	private static int FindPossibleMarkerSuffixLength(string text, string marker)
	{
		var maxLength = Math.Min(text.Length, marker.Length - 1);

		for (var length = maxLength; length > 0; length--)
		{
			if (string.Compare(
				text,
				text.Length - length,
				marker,
				0,
				length,
				StringComparison.OrdinalIgnoreCase) == 0)
			{
				return length;
			}
		}

		return 0;
	}

	private static void Emit(List<StreamChunk> chunks, string text, bool isThinking)
	{
		if (text.Length == 0)
		{
			return;
		}

		chunks.Add(new StreamChunk
		{
			Type = isThinking ? StreamChunkType.Reasoning : StreamChunkType.Content,
			Text = text
		});
	}
}