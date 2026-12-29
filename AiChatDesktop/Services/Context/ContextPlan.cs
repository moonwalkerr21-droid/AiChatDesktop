using AiChatDesktop.Models;

namespace AiChatDesktop.Services.Context;

internal sealed record ContextPlan(
    List<Message> Messages,
    long Tokens,
    int Limit,
    int Omitted,
    string Summary)
{
    public string? Error => Tokens > Limit
        ? $"Для запроса нужно примерно {Tokens:N0} токенов при лимите {Limit:N0}. Увеличьте бюджет, снимите закрепления или сократите запрос."
        : null;
}
