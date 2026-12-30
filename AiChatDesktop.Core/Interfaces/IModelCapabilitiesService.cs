using AiChatDesktop.Models.Enums;

namespace AiChatDesktop.Services.Interfaces;

/// <summary>
/// Определяет возможности модели с учётом провайдера и источника API.
/// </summary>
public interface IModelCapabilitiesService
{
	/// <summary>
	/// Проверяет наличие любого правила поддержки веб-поиска.
	/// </summary>
	bool SupportsWebSearch(string? modelId);

	/// <summary>
	/// Проверяет поддержку веб-поиска для выбранного API.
	/// </summary>
	bool SupportsWebSearch(
		string? modelId,
		ProviderType provider,
		ApiSourceType apiSource);

	/// <summary>
	/// Проверяет поддержку изображений для выбранного API.
	/// </summary>
	bool SupportsVision(
		string? modelId,
		ProviderType provider,
		ApiSourceType apiSource);

	/// <summary>
	/// Определяет принадлежность модели к семейству Anthropic.
	/// </summary>
	bool IsAnthropicModel(string? modelId);
}