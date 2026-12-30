using AiChatDesktop.Core.Interfaces;
using AiChatDesktop.Core.Models;
using AiChatDesktop.Infrastructure;
using System.Windows.Threading;

namespace AiChatDesktop.Services;

/// <summary>
/// Связывает поток провайдера с буфером обновления сообщения WPF.
/// </summary>
public sealed class AssistantStream(IChatGenerationService generation)
{
	#region Public
	/// <summary>
	/// Обрабатывает поток в фоне и завершает буфер в диспетчере интерфейса.
	/// </summary>
	public async Task RunAsync(
		Chat chat,
		IReadOnlyList<Message> history,
		Message answer,
		bool search,
		CancellationToken token)
	{
		using var buffer = new MessageStreamUpdateBuffer(
			answer,
			Dispatcher.CurrentDispatcher);

		try
		{
			var stream = generation.GenerateAsync(chat, history, search, token);

			await foreach (var chunk in stream.WithCancellation(token).ConfigureAwait(false))
			{
				token.ThrowIfCancellationRequested();
				buffer.Append(chunk);
			}
		}
		finally
		{
			buffer.Complete();
		}
	}
	#endregion
}
