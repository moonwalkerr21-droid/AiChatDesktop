using AiChatDesktop.Core.Models;

namespace AiChatDesktop.Core.Interfaces
{
	/// <summary>
	/// Универсальный интерфейс сервиса генерации ответов.
	/// </summary>
	public interface IChatCompletionService
	{
		/// <summary>
		/// Потоково отправляет диалог и возвращает фрагменты ответа.
		/// </summary>
		/// <param name="messages">Список сообщений.</param>
		/// <param name="model">Идентификатор модели.</param>
		/// <param name="settings">Настройки выбранного профиля.</param>
		/// <param name="enableWebSearch">Разрешить веб-поиск.</param>
		/// <param name="cancellationToken">Токен отмены.</param>
		IAsyncEnumerable<StreamChunk> StreamMessageAsync(
			IReadOnlyList<Message> messages,
			string model,
			AppSettings settings,
			bool enableWebSearch,
			CancellationToken cancellationToken
		);
	}
}
