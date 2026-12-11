using AiChatDesktop.Models.Dto;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace AiChatDesktop.Infrastructure;

/// <summary>
/// Парсер Server-Sent Events потока.
/// </summary>
public static class SseParser
{
    private const string EventPrefix = "event:";
    private const string DataPrefix = "data:";

    /// <summary>
    /// Читает SSE-поток и выдаёт события по мере поступления.
    /// </summary>
    /// <param name="stream">Поток ответа API.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Асинхронная последовательность событий SSE.</returns>
    public static async IAsyncEnumerable<StreamEvent> ParseAsync(
        Stream stream,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
        string? eventType = null;
        var dataBuilder = new StringBuilder();

        while (true)
        {
            var line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
            if (line is null)
            {
                yield break;
            }

            if (line.Length == 0)
            {
                if (eventType is not null || dataBuilder.Length > 0)
                {
                    yield return new StreamEvent
                    {
                        EventType = eventType ?? string.Empty,
                        Data = dataBuilder.ToString()
                    };
                    eventType = null;
                    dataBuilder.Clear();
                }
                continue;
            }

            if (line.StartsWith(EventPrefix))
            {
                eventType = line[EventPrefix.Length..].Trim();
            }
            else if (line.StartsWith(DataPrefix))
            {
                dataBuilder.AppendLine(line[DataPrefix.Length..].Trim());
            }
        }
    }
}
