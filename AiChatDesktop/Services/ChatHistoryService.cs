using AiChatDesktop.Models;
using AiChatDesktop.Models.Exceptions;
using AiChatDesktop.Services.Interfaces;

namespace AiChatDesktop.Services;

/// <summary>
/// Предоставляет операции над историей чатов.
/// </summary>
public sealed class ChatHistoryService : IChatHistoryService
{
    #region Data
    private readonly IChatStorageService _storage;
    #endregion

    #region .ctor
    /// <summary>
    /// Инициализирует сервис истории чатов.
    /// </summary>
    /// <param name="storage">Сервис локального хранения чатов.</param>
    public ChatHistoryService(IChatStorageService storage)
    {
        _storage = storage
            ?? throw new ArgumentNullException(nameof(storage));
    }
    #endregion

    #region Public
    /// <inheritdoc />
    public bool TryAppendMessage(
        Chat chat,
        Message message,
        out string? error)
    {
        ArgumentNullException.ThrowIfNull(chat);
        ArgumentNullException.ThrowIfNull(message);

        chat.Messages.Add(message);

        if (TrySaveChat(chat, out error))
        {
            return true;
        }

        chat.Messages.Remove(message);
        return false;
    }

    /// <inheritdoc />
    public bool TryReplaceFromMessage(
        Chat chat,
        Guid messageId,
        Message replacement,
        out string? error)
    {
        ArgumentNullException.ThrowIfNull(chat);
        ArgumentNullException.ThrowIfNull(replacement);

        if (replacement.ChatId != chat.Id)
        {
            error = "Сообщение относится к другому чату.";
            return false;
        }

        var index = chat.Messages.FindIndex(
            message => message.Id == messageId);

        if (index < 0)
        {
            error = "Редактируемое сообщение больше не существует.";
            return false;
        }

        if (replacement.Id != messageId)
        {
            error = "Идентификатор нового сообщения не совпадает с исходным.";
            return false;
        }

        var previousMessages = chat.Messages.ToList();

        chat.Messages.RemoveRange(
            index,
            chat.Messages.Count - index);

        chat.Messages.Add(replacement);

        if (TrySaveChat(chat, out error))
        {
            return true;
        }

        chat.Messages.Clear();
        chat.Messages.AddRange(previousMessages);

        return false;
    }

    /// <inheritdoc />
    public bool TrySaveChat(
        Chat chat,
        out string? error)
    {
        ArgumentNullException.ThrowIfNull(chat);

        try
        {
            _storage.SaveChat(chat);

            error = null;
            return true;
        }
        catch (StorageException ex)
        {
            error = ex.Message;
            return false;
        }
        catch (Exception ex)
        {
            error = $"Не удалось сохранить историю чата: {ex.Message}";
            return false;
        }
    }

    /// <inheritdoc />
    public bool TryRemoveMessage(
        Chat chat,
        Guid messageId,
        out string? error)
    {
        ArgumentNullException.ThrowIfNull(chat);

        var index = chat.Messages.FindIndex(
            message => message.Id == messageId);

        if (index < 0)
        {
            error = null;
            return false;
        }

        var message = chat.Messages[index];

        chat.Messages.RemoveAt(index);

        if (TrySaveChat(chat, out error))
        {
            return true;
        }

        chat.Messages.Insert(index, message);

        return false;
    }
    #endregion
}