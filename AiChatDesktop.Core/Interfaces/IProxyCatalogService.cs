using AiChatDesktop.Core.Dto;

namespace AiChatDesktop.Core.Interfaces
{
	/// <summary>
	/// Сервис получения каталога моделей от ProxyAPI.
	/// </summary>
	public interface IProxyCatalogService
	{
		/// <summary>
		/// Загружает список моделей с <c>GET https://api.proxyapi.ru/v1/models</c>.
		/// </summary>
		/// <param name="profileId">Профиль ProxyAPI.</param>
		/// <param name="cancellationToken">Токен отмены.</param>
		/// <returns>Отсортированный по провайдеру и идентификатору список моделей.</returns>
		Task<IReadOnlyList<ProxyModelInfo>> GetCatalogAsync(
			Guid profileId,
			CancellationToken cancellationToken
		);
	}
}
