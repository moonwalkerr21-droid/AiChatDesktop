using AiChatDesktop.Core.Enums;
using AiChatDesktop.Core.Models;
using System.Text;
using System.Windows.Threading;

namespace AiChatDesktop.Infrastructure;

/// <summary>
/// Собирает фрагменты потокового ответа и ограничивает частоту обновления интерфейса.
/// </summary>
internal sealed class MessageStreamUpdateBuffer : IDisposable
{
    #region Data
    private static readonly TimeSpan FlushInterval = TimeSpan.FromMilliseconds(100);

    private readonly object _syncRoot = new();

    private readonly Message _message;
    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _timer;

    private readonly StringBuilder _contentBuffer = new();
    private readonly StringBuilder _reasoningBuffer = new();

    private bool _isCompleted;
    #endregion

    #region .ctor
    /// <summary>
    /// Инициализирует буфер потокового ответа.
    /// </summary>
    public MessageStreamUpdateBuffer(
        Message message,
        Dispatcher dispatcher)
    {
        _message = message
            ?? throw new ArgumentNullException(nameof(message));

        _dispatcher = dispatcher
            ?? throw new ArgumentNullException(nameof(dispatcher));

        _dispatcher.VerifyAccess();

        _message.BeginStreaming();

        _timer = new DispatcherTimer(
            DispatcherPriority.Background,
            _dispatcher)
        {
            Interval = FlushInterval
        };

        _timer.Tick += OnTimerTick;
        _timer.Start();
    }
    #endregion

    #region Public
    /// <summary>
    /// Добавляет входящий фрагмент в соответствующий буфер.
    /// </summary>
    public void Append(StreamChunk chunk)
    {
        ArgumentNullException.ThrowIfNull(chunk);

        if (string.IsNullOrEmpty(chunk.Text))
        {
            return;
        }

        lock (_syncRoot)
        {
            if (_isCompleted)
            {
                return;
            }

            if (chunk.Type == StreamChunkType.Reasoning)
            {
                _reasoningBuffer.Append(chunk.Text);
            }
            else
            {
                _contentBuffer.Append(chunk.Text);
            }
        }
    }

    /// <summary>
    /// Немедленно публикует оставшиеся данные и останавливает таймер.
    /// </summary>
    public void Complete()
    {
        if (_dispatcher.CheckAccess())
        {
            CompleteCore();
            return;
        }

        if (_dispatcher.HasShutdownStarted
            || _dispatcher.HasShutdownFinished)
        {
            DiscardPending();
            return;
        }

        try
        {
            _dispatcher.Invoke(
                (Action)CompleteCore,
                DispatcherPriority.Send);
        }
        catch (InvalidOperationException)
        {
            DiscardPending();
        }
        catch (TaskCanceledException)
        {
            DiscardPending();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Complete();
    }
    #endregion

    #region Private
    /// <summary>
    /// Обрабатывает срабатывание таймера.
    /// </summary>
    private void OnTimerTick(object? sender, EventArgs e)
    {
        FlushPending();
    }

    /// <summary>
    /// Извлекает накопленные данные и обновляет модель сообщения.
    /// </summary>
    private void FlushPending()
    {
        string content;
        string reasoning;

        lock (_syncRoot)
        {
            if (_isCompleted)
            {
                return;
            }

            content = _contentBuffer.ToString();
            reasoning = _reasoningBuffer.ToString();

            _contentBuffer.Clear();
            _reasoningBuffer.Clear();
        }

        ApplyPending(content, reasoning);
    }

    /// <summary>
    /// Применяет накопленные фрагменты к сообщению.
    /// </summary>
    private void ApplyPending(string content, string reasoning)
    {
        if (!string.IsNullOrEmpty(reasoning))
        {
            _message.ReasoningText += reasoning;
        }

        if (!string.IsNullOrEmpty(content))
        {
            _message.AppendStreamingText(content);
        }
    }

    /// <summary>
    /// Завершает потоковую генерацию и публикует оставшиеся фрагменты.
    /// </summary>
    private void CompleteCore()
    {
        string content;
        string reasoning;

        lock (_syncRoot)
        {
            if (_isCompleted)
            {
                return;
            }

            _isCompleted = true;

            content = _contentBuffer.ToString();
            reasoning = _reasoningBuffer.ToString();

            _contentBuffer.Clear();
            _reasoningBuffer.Clear();
        }

        _timer.Stop();
        _timer.Tick -= OnTimerTick;

        ApplyPending(content, reasoning);

        _message.CompleteStreaming();
    }

    /// <summary>
    /// Отбрасывает оставшиеся данные после завершения работы Dispatcher.
    /// </summary>
    private void DiscardPending()
    {
        lock (_syncRoot)
        {
            if (_isCompleted)
            {
                return;
            }

            _isCompleted = true;

            _contentBuffer.Clear();
            _reasoningBuffer.Clear();
        }
    }
    #endregion
}