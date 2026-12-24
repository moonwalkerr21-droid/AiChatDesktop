using AiChatDesktop.Models.Enums;

namespace AiChatDesktop.Services.Interfaces;

/// <summary>
/// Предоставляет фабрику сервисов работы с API-провайдерами.
/// </summary>
public interface IChatServiceFactory
{
    /// <summary>
    /// Возвращает сервис выбранного API-провайдера.
    /// </summary>
    /// <param name="provider">Формат API-провайдера.</param>
    /// <returns>Сервис потоковой генерации.</returns>
    IChatCompletionService GetService(ProviderType provider);
}