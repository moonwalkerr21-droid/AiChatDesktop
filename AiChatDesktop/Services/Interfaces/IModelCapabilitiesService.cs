using AiChatDesktop.Models.Enums;

namespace AiChatDesktop.Services.Interfaces;

/// <summary>
/// Определяет возможности модели с учётом конкретного API-провайдера и источника API.
/// </summary>
public interface IModelCapabilitiesService
{
	/// <summary>
	/// Совместимый общий запрос: проверяет наличие любого правила веб-поиска.
	/// Для принятия решения об отображении/отправке веб-поиска используйте
	/// перегрузку с provider и apiSource.
	/// </summary>
	bool SupportsWebSearch(string? modelId);

	/// <summary>
	/// Проверяет поддержку веб-поиска именно для выбранного маршрута.
	/// </summary>
	bool SupportsWebSearch(string? modelId, ProviderType provider, ApiSourceType apiSource);

	/// <summary>
	/// Возвращает true, если модель относится к семейству Anthropic (Claude).
	/// </summary>
	bool IsAnthropicModel(string? modelId);
}