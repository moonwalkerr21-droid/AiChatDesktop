using AiChatDesktop.Models;
using AiChatDesktop.Models.Exceptions;
using AiChatDesktop.Services.Interfaces;
using LiteDB;
using System.IO;

namespace AiChatDesktop.Services;

/// <summary>
/// Реализация <see cref="IChatStorageService"/>.
/// </summary>
public class ChatStorageService : IChatStorageService, IDisposable
{
    private const string DatabaseFileName = "chats.db";
    private readonly LiteDatabase _database;
    private readonly ILiteCollection<Chat> _chats;

    /// <summary>
    /// Открывает или создаёт локальную базу данных рядом с .exe.
    /// </summary>
    public ChatStorageService()
    {
        var path = Path.Combine(AppContext.BaseDirectory, DatabaseFileName);
        try
        {
            _database = new LiteDatabase(path);
            _chats = _database.GetCollection<Chat>("chats");
        }
        catch (Exception ex)
        {
            throw new StorageException("Не удалось открыть локальную базу данных чатов.", ex);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<Chat> GetAllChats()
    {
        try
        {
            return _chats.FindAll().OrderByDescending(c => c.UpdatedAt).ToList();
        }
        catch (Exception ex)
        {
            throw new StorageException("Не удалось загрузить список чатов.", ex);
        }
    }

    /// <inheritdoc />
    public Chat? GetChat(Guid chatId)
    {
        try
        {
            return _chats.FindById(chatId);
        }
        catch (Exception ex)
        {
            throw new StorageException($"Не удалось загрузить чат {chatId}.", ex);
        }
    }

    /// <inheritdoc />
    public void SaveChat(Chat chat)
    {
        try
        {
            chat.UpdatedAt = DateTime.UtcNow;
            _chats.Upsert(chat);
        }
        catch (Exception ex)
        {
            throw new StorageException($"Не удалось сохранить чат {chat.Id}.", ex);
        }
    }

    /// <inheritdoc />
    public void DeleteChat(Guid chatId)
    {
        try
        {
            _chats.Delete(chatId);
        }
        catch (Exception ex)
        {
            throw new StorageException($"Не удалось удалить чат {chatId}.", ex);
        }
    }

    /// <summary>
    /// Освобождает ресурсы LiteDB.
    /// </summary>
    public void Dispose() => _database.Dispose();
}
