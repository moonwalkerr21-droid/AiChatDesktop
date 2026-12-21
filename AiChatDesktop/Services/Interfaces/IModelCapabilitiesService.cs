namespace AiChatDesktop.Services.Interfaces;

/// <summary>
/// Сервис определения возможностей модели по внешнему конфигу.
/// </summary>
public interface IModelCapabilitiesService
{
	/// <summary>
	/// Проверяет, поддерживает ли модель веб-поиск согласно паттернам из model-capabilities.json.
	/// </summary>
	bool SupportsWebSearch(string? modelId);

	/// <summary>
	/// Возвращает true, если модель относится к семейству Anthropic (Claude).
	/// </summary>
	bool IsAnthropicModel(string? modelId);
}