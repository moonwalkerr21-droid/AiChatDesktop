using AiChatDesktop.Models.Dto;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace AiChatDesktop.Infrastructure;

/// <summary>
/// Читает поток Server-Sent Events согласно формату SSE.
/// </summary>
public static class SseParser
{
    #region Data
    private const int MaximumLineLength = 256 * 1024;
    private const int MaximumEventLength = 1024 * 1024;
    #endregion

    #region Public
    /// <summary>
    /// Читает SSE-поток и выдаёт события по мере поступления.
    /// </summary>
    /// <param name="stream">Входящий поток.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Последовательность полученных SSE-событий.</returns>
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
            cancellationToken.ThrowIfCancellationRequested();

            var line = await reader.ReadLineAsync(cancellationToken)
                .ConfigureAwait(false);

            if (line is null)
            {
                break;
            }

            if (line.Length > MaximumLineLength)
            {
                throw new InvalidDataException(
                    $"Длина строки SSE превышает допустимый предел {MaximumLineLength} символов.");
            }

            if (line.Length == 0)
            {
                if (hasDataField)
                {
                    yield return CreateEvent(eventType, dataBuilder);
                }

                ResetEventState(
                    ref eventType,
                    dataBuilder,
                    ref hasDataField);

                continue;
            }

            if (line[0] == ':')
            {
                continue;
            }

            var separatorIndex = line.IndexOf(':');

            var fieldName = separatorIndex >= 0
                ? line[..separatorIndex]
                : line;

            var fieldValue = separatorIndex >= 0
                ? line[(separatorIndex + 1)..]
                : string.Empty;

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
                    AppendData(
                        dataBuilder,
                        fieldValue,
                        hasDataField);

                    hasDataField = true;
                    break;
            }
        }

        if (hasDataField)
        {
            yield return CreateEvent(eventType, dataBuilder);
        }
    }
    #endregion

    #region Private
    /// <summary>
    /// Добавляет строку данных с проверкой максимального размера события.
    /// </summary>
    private static void AppendData(
        StringBuilder dataBuilder,
        string fieldValue,
        bool hasDataField)
    {
        var separatorLength = hasDataField ? 1 : 0;

        var newLength = (long)dataBuilder.Length
            + separatorLength
            + fieldValue.Length;

        if (newLength > MaximumEventLength)
        {
            throw new InvalidDataException(
                $"Размер SSE-события превышает допустимый предел {MaximumEventLength} символов.");
        }

        if (hasDataField)
        {
            dataBuilder.Append('\n');
        }

        dataBuilder.Append(fieldValue);
    }

    /// <summary>
    /// Создаёт объект SSE-события из накопленных данных.
    /// </summary>
    private static StreamEvent CreateEvent(
        string? eventType,
        StringBuilder dataBuilder)
    {
        return new StreamEvent
        {
            EventType = eventType ?? string.Empty,
            Data = dataBuilder.ToString()
        };
    }

    /// <summary>
    /// Сбрасывает состояние текущего события.
    /// </summary>
    private static void ResetEventState(
        ref string? eventType,
        StringBuilder dataBuilder,
        ref bool hasDataField)
    {
        eventType = null;
        dataBuilder.Clear();
        hasDataField = false;
    }
    #endregion
}