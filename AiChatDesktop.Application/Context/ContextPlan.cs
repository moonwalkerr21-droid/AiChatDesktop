using AiChatDesktop.Core.Models;

namespace AiChatDesktop.Application.Context;

/// <summary>
/// Состав запроса и его предварительная стоимость.
/// </summary>
public sealed record ContextPlan(
	List<Message> Messages,
	long Tokens,
	int Limit,
	int Omitted,
	string Summary)
{
	#region Properties
	public string? Error => Tokens > Limit
		? $"Для запроса нужно примерно {Tokens:N0} токенов при лимите {Limit:N0}. Увеличьте бюджет, снимите закрепления или сократите запрос."
		: null;
	#endregion
}
