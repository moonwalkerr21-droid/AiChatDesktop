using AiChatDesktop.Models;
using System.Text;
using System.Windows.Threading;

namespace AiChatDesktop.Infrastructure;

/// <summary>
/// Собирает мелкие SSE-фрагменты и обновляет модель сообщения ограниченное число
/// раз в секунду. Все изменения Message выполняются в WPF Dispatcher.
/// </summary>
internal sealed class MessageStreamUpdateBuffer : IDisposable
{
	private static readonly TimeSpan FlushInterval = TimeSpan.FromMilliseconds(80);

	private readonly Message _message;
	private readonly Dispatcher _dispatcher;
	private readonly DispatcherTimer _timer;
	private readonly StringBuilder _contentBuffer = new();
	private readonly StringBuilder _reasoningBuffer = new();

	private bool _isCompleted;

	public MessageStreamUpdateBuffer(Message message, Dispatcher dispatcher)
	{
		_message = message ?? throw new ArgumentNullException(nameof(message));
		_dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));

		_timer = new DispatcherTimer(DispatcherPriority.Background, _dispatcher)
		{
			Interval = FlushInterval
		};
		_timer.Tick += OnTimerTick;
		_timer.Start();
	}

	/// <summary>
	/// Добавляет входящий фрагмент в соответствующий буфер. Метод безопасно
	/// вызывается и не из UI-потока — запись будет перенесена в Dispatcher.
	/// </summary>
	public void Append(StreamChunk chunk)
	{
		ArgumentNullException.ThrowIfNull(chunk);

		if (!_dispatcher.CheckAccess())
		{
			if (!_dispatcher.HasShutdownStarted && !_dispatcher.HasShutdownFinished)
			{
				_dispatcher.Invoke(() => AppendCore(chunk));
			}

			return;
		}

		AppendCore(chunk);
	}

	/// <summary>
	/// Немедленно публикует накопленные данные и останавливает таймер.
	/// </summary>
	public void Complete()
	{
		if (!_dispatcher.CheckAccess())
		{
			if (!_dispatcher.HasShutdownStarted && !_dispatcher.HasShutdownFinished)
			{
				_dispatcher.Invoke(CompleteCore);
			}

			return;
		}

		CompleteCore();
	}

	public void Dispose()
	{
		Complete();
	}

	private void AppendCore(StreamChunk chunk)
	{
		if (_isCompleted || string.IsNullOrEmpty(chunk.Text))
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

	private void OnTimerTick(object? sender, EventArgs e)
	{
		FlushPending();
	}

	private void FlushPending()
	{
		if (_isCompleted)
		{
			return;
		}

		if (_reasoningBuffer.Length > 0)
		{
			var reasoning = _reasoningBuffer.ToString();
			_reasoningBuffer.Clear();
			_message.ReasoningText += reasoning;
		}

		if (_contentBuffer.Length > 0)
		{
			var content = _contentBuffer.ToString();
			_contentBuffer.Clear();
			_message.Text += content;
		}
	}

	private void CompleteCore()
	{
		if (_isCompleted)
		{
			return;
		}

		_timer.Stop();
		_timer.Tick -= OnTimerTick;
		FlushPending();
		_isCompleted = true;
	}
}