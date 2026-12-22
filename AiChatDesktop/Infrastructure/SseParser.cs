using AiChatDesktop.Models.Dto;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace AiChatDesktop.Infrastructure;

/// <summary>
/// Читает поток Server-Sent Events согласно формату SSE.
/// Поддерживает многострочные data-поля, комментарии и событие в конце потока
/// даже в том случае, если сервер не прислал завершающую пустую строку.
/// </summary>
public static class SseParser
{
	/// <summary>
	/// Читает SSE-поток и выдаёт события по мере поступления.
	/// </summary>
	public static async IAsyncEnumerable<StreamEvent> ParseAsync(
		Stream stream,
		[EnumeratorCancellation] CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(stream);

		using var reader = new StreamReader(
			stream,
			Encoding.UTF8,
			detectEncodingFromByteOrderMarks: true,
			bufferSize: 1024,
			leaveOpen: true);

		string? eventType = null;
		var dataBuilder = new StringBuilder();
		var hasDataField = false;

		while (true)
		{
			var line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
			if (line is null)
			{
				break;
			}

			if (line.Length == 0)
			{
				if (hasDataField)
				{
					yield return CreateEvent(eventType, dataBuilder);
				}

				ResetEventState(ref eventType, dataBuilder, ref hasDataField);
				continue;
			}

			if (line[0] == ':')
			{
				continue;
			}

			var separatorIndex = line.IndexOf(':');
			var fieldName = separatorIndex >= 0 ? line[..separatorIndex] : line;
			var fieldValue = separatorIndex >= 0 ? line[(separatorIndex + 1)..] : string.Empty;

			if (fieldValue.StartsWith(' '))
			{
				fieldValue = fieldValue[1..];
			}

			switch (fieldName)
			{
				case "event":
					eventType = fieldValue;
					break;

				case "data":
					if (hasDataField)
					{
						dataBuilder.Append('\n');
					}

					dataBuilder.Append(fieldValue);
					hasDataField = true;
					break;
			}
		}

		if (hasDataField)
		{
			yield return CreateEvent(eventType, dataBuilder);
		}
	}

	private static StreamEvent CreateEvent(string? eventType, StringBuilder dataBuilder)
	{
		return new StreamEvent
		{
			EventType = eventType ?? string.Empty,
			Data = dataBuilder.ToString()
		};
	}

	private static void ResetEventState(
		ref string? eventType,
		StringBuilder dataBuilder,
		ref bool hasDataField)
	{
		eventType = null;
		dataBuilder.Clear();
		hasDataField = false;
	}
}