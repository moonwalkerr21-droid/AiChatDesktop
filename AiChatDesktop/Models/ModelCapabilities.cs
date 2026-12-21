using System.Text.Json.Serialization;

namespace AiChatDesktop.Models;

/// <summary>
/// Описание возможностей моделей (читается из model-capabilities.json).
/// </summary>
public class ModelCapabilities
{
	/// <summary>
	/// Паттерны (с поддержкой *) для моделей, поддерживающих веб-поиск.
	/// Проверяются и полный id (например, "anthropic/claude-opus-5-5"),
	/// и короткое имя после слэша ("claude-opus-5-5").
	/// </summary>
	[JsonPropertyName("webSearchPatterns")]
	public List<string> WebSearchPatterns
	{
		get;
		set;
	} = new();

	/// <summary>
	/// Возвращает набор паттернов по умолчанию.
	/// </summary>
	public static ModelCapabilities CreateDefault()
	{
		return new ModelCapabilities
		{
			WebSearchPatterns = new List<string>
			{
				"claude-*",
				"gpt-*",
				"deepseek-v4-pro*",
				"deepseek-v4.1-flash*"
			}
		};
	}
}