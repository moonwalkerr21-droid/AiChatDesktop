using AiChatDesktop.Core.Enums;
using AiChatDesktop.Core.Models;

namespace AiChatDesktop.Core.Interfaces
{
	/// <summary>
	/// Определяет возможности модели с учётом провайдера и источника API.
	/// </summary>
	public interface IModelCapabilitiesService
	{
		/// <summary>
		/// Определяет доступные инструменты и протокол поиска с учётом настроек профиля.
		/// </summary>
		/// <param name="modelId">Идентификатор модели.</param>
		/// <param name="provider">Формат сообщений.</param>
		/// <param name="settings">Настройки выбранного профиля.</param>
		ModelAccess Resolve(
			string? modelId,
			ProviderType provider,
			AppSettings settings
		);

		/// <summary>
		/// Проверяет наличие любого правила поддержки веб-поиска.
		/// </summary>
		/// <param name="modelId">Идентификатор модели.</param>
		/// <returns>Результат проверки модели.</returns>
		bool SupportsWebSearch(string? modelId);

		/// <summary>
		/// Проверяет поддержку веб-поиска для выбранного API.
		/// </summary>
		/// <param name="modelId">Идентификатор модели.</param>
		/// <param name="provider">Формат API провайдера.</param>
		/// <param name="apiSource">Источник API.</param>
		/// <returns>Результат проверки модели.</returns>
		bool SupportsWebSearch(
			string? modelId,
			ProviderType provider,
			ApiSourceType apiSource
		);

		/// <summary>
		/// Проверяет поддержку изображений для выбранного API.
		/// </summary>
		/// <param name="modelId">Идентификатор модели.</param>
		/// <param name="provider">Формат API провайдера.</param>
		/// <param name="apiSource">Источник API.</param>
		/// <returns>Результат проверки модели.</returns>
		bool SupportsVision(
			string? modelId,
			ProviderType provider,
			ApiSourceType apiSource
		);

		/// <summary>
		/// Определяет принадлежность модели к семейству Anthropic.
		/// </summary>
		/// <param name="modelId">Идентификатор модели.</param>
		/// <returns>Результат проверки модели.</returns>
		bool IsAnthropicModel(string? modelId);
	}
}
