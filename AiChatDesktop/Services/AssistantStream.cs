using System.Windows.Threading;
using AiChatDesktop.Core.Interfaces;
using AiChatDesktop.Core.Models;
using AiChatDesktop.Infrastructure;

namespace AiChatDesktop.Services
{
	/// <summary>
	/// Связывает поток провайдера с буфером обновления сообщения WPF.
	/// </summary>
	public sealed class AssistantStream
	{
		#region Data
		#region Fields
		private readonly IChatGenerationService _generation;
		#endregion
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует новый экземпляр типа <see cref="AssistantStream" />.
		/// </summary>
		/// <param name="generation">Сервис генерации ответов.</param>
		public AssistantStream(
			IChatGenerationService generation
		)
		{
			_generation = generation
				?? throw new ArgumentNullException(nameof(generation));
		}
		#endregion

		#region Public
		/// <summary>
		/// Обрабатывает поток в фоне и завершает буфер в диспетчере интерфейса.
		/// </summary>
		/// <param name="chat">Чат для выполнения операции.</param>
		/// <param name="history">История сообщений.</param>
		/// <param name="answer">Сообщение для накопления ответа.</param>
		/// <param name="search">Признак использования веб-поиска.</param>
		/// <param name="token">Токен отмены.</param>
		public async Task RunAsync(
			Chat chat,
			IReadOnlyList<Message> history,
			Message answer,
			bool search,
			CancellationToken token
		)
		{
			using (var buffer = new MessageStreamUpdateBuffer(
				answer,
				Dispatcher.CurrentDispatcher))
			{
				try
				{
					var stream = _generation.GenerateAsync(chat, history, search, token);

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
		}
		#endregion
	}
}
