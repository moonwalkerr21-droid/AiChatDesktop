using AiChatDesktop.Core.Models;

namespace AiChatDesktop.Application.Context
{
	/// <summary>
	/// Состав запроса и его предварительная стоимость.
	/// </summary>
	/// <param name="Messages">Подготовленные сообщения.</param>
	/// <param name="Tokens">Оценка числа входных токенов.</param>
	/// <param name="Limit">Бюджет входных токенов.</param>
	/// <param name="Omitted">Количество пропущенных сообщений.</param>
	/// <param name="Summary">Архивные цитаты.</param>
	public sealed record ContextPlan(
		List<Message> Messages,
		long Tokens,
		int Limit,
		int Omitted,
		string Summary
	)
	{
		/// <summary>
		/// Возвращает подсказку при превышении бюджета входных токенов.
		/// </summary>
		public string? Error => Tokens > Limit
			? $"Для запроса нужно примерно {Tokens:N0} токенов при лимите {Limit:N0}. Увеличьте бюджет, снимите закрепления или сократите запрос."
			: null;
	}
}
