using AiChatDesktop.Infrastructure;
using AiChatDesktop.Models;
using AiChatDesktop.Models.Exceptions;
using AiChatDesktop.Services.Interfaces;
using LiteDB;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace AiChatDesktop.Services;

/// <summary>
/// Локальное хранилище чатов.
/// </summary>
public class ChatStorageService : IChatStorageService, IDisposable
{
    #region Data
    private const string LegacyDatabaseFileName = "chats.db";
    private const string EncryptedDatabaseFileName = "chats.encrypted.db";
    private const string DatabaseKeyFileName = "chats.db.key";
    private const string ChatsCollectionName = "chats";

    private readonly LiteDatabase _database;
    private readonly ILiteCollection<Chat> _chats;
    #endregion

    #region .ctor
    /// <summary>
    /// Инициализирует экземпляр типа <see cref="ChatStorageService"/>.
    /// </summary>
    public ChatStorageService()
    {
        var directory = AppContext.BaseDirectory;

        var legacyPath = Path.Combine(directory, LegacyDatabaseFileName);
        var encryptedPath = Path.Combine(directory, EncryptedDatabaseFileName);
        var keyPath = Path.Combine(directory, DatabaseKeyFileName);

        try
        {
            var password = LoadOrCreateDatabasePassword(
                keyPath,
                encryptedPath);

            EnsureEncryptedDatabase(
                legacyPath,
                encryptedPath,
                password);

            _database = new LiteDatabase(new ConnectionString
            {
                Filename = encryptedPath,
                Password = password
            });

            _chats = _database.GetCollection<Chat>(ChatsCollectionName);

            _chats.EnsureIndex(chat => chat.UpdatedAt);
        }
        catch (Exception ex)
        {
            throw new StorageException(
                "Не удалось открыть зашифрованную базу чатов. Не удаляйте chats.db.key и не переносите зашифрованную базу без резервного способа восстановления.",
                ex);
        }
    }
    #endregion

    #region Public
    /// <inheritdoc />
    public IReadOnlyList<Chat> GetAllChats()
    {
        try
        {
            return _chats.Query()
                .OrderByDescending(chat => chat.UpdatedAt)
                .ToList();
        }
        catch (Exception ex)
        {
            throw new StorageException(
                "Не удалось загрузить список чатов.",
                ex);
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
            throw new StorageException(
                $"Не удалось загрузить чат {chatId}.",
                ex);
        }
    }

    /// <inheritdoc />
    public void SaveChat(Chat chat)
    {
        ArgumentNullException.ThrowIfNull(chat);

        try
        {
            chat.UpdatedAt = DateTime.UtcNow;
            _chats.Upsert(chat);
        }
        catch (Exception ex)
        {
            throw new StorageException(
                $"Не удалось сохранить чат {chat.Id}.",
                ex);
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
            throw new StorageException(
                $"Не удалось удалить чат {chatId}.",
                ex);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _database.Dispose();
    }
    #endregion

    #region Private
    /// <summary>
    /// Загружает пароль базы или создаёт новый.
    /// </summary>
    private static string LoadOrCreateDatabasePassword(
        string keyPath,
        string encryptedDatabasePath)
    {
        if (File.Exists(keyPath))
        {
            var protectedKey = File.ReadAllText(keyPath).Trim();

            return WindowsDpapi.UnprotectString(protectedKey);
        }

        if (File.Exists(encryptedDatabasePath))
        {
            throw new InvalidOperationException(
                "Найдена зашифрованная база, но отсутствует chats.db.key. Создавать новую базу вместо существующей небезопасно.");
        }

        var password = Convert.ToHexString(
            RandomNumberGenerator.GetBytes(32));

        AtomicFile.WriteAllText(
            keyPath,
            WindowsDpapi.ProtectString(password));

        return password;
    }

    /// <summary>
    /// Проверяет наличие зашифрованной базы и при необходимости выполняет миграцию.
    /// </summary>
    private static void EnsureEncryptedDatabase(
        string legacyPath,
        string encryptedPath,
        string password)
    {
        var legacyLogPath = legacyPath + "-log";

        if (File.Exists(encryptedPath))
        {
            VerifyEncryptedDatabase(
                encryptedPath,
                password,
                expectedChats: null);

            DeleteLegacyDatabaseFiles(legacyPath);

            return;
        }

        if (!File.Exists(legacyPath))
        {
            if (File.Exists(legacyLogPath))
            {
                throw new InvalidOperationException(
                    "Обнаружен журнал старой базы chats.db-log без основного chats.db. Автоматическое создание новой базы отменено, чтобы не скрыть возможную потерю данных.");
            }

            CreateEmptyEncryptedDatabase(
                encryptedPath,
                password);

            VerifyEncryptedDatabase(
                encryptedPath,
                password,
                expectedChats: Array.Empty<Chat>());

            return;
        }

        MigrateLegacyDatabase(
            legacyPath,
            encryptedPath,
            password);
    }

    /// <summary>
    /// Переносит данные из старой базы в зашифрованную.
    /// </summary>
    private static void MigrateLegacyDatabase(
        string legacyPath,
        string encryptedPath,
        string password)
    {
        var temporaryPath = encryptedPath + ".migration.tmp";

        if (File.Exists(temporaryPath))
        {
            File.Delete(temporaryPath);
        }

        try
        {
            List<Chat> chats;

            using (var legacyDatabase = new LiteDatabase(legacyPath))
            {
                chats = legacyDatabase
                    .GetCollection<Chat>(ChatsCollectionName)
                    .FindAll()
                    .ToList();
            }

            using (var encryptedDatabase = new LiteDatabase(new ConnectionString
            {
                Filename = temporaryPath,
                Password = password
            }))
            {
                var targetChats = encryptedDatabase
                    .GetCollection<Chat>(ChatsCollectionName);

                foreach (var chat in chats)
                {
                    targetChats.Upsert(chat);
                }
            }

            VerifyEncryptedDatabase(
                temporaryPath,
                password,
                chats);

            File.Move(
                temporaryPath,
                encryptedPath);

            DeleteLegacyDatabaseFiles(legacyPath);
        }
        finally
        {
            try
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }

                if (File.Exists(temporaryPath + "-log"))
                {
                    File.Delete(temporaryPath + "-log");
                }
            }
            catch
            {
            }
        }
    }

    /// <summary>
    /// Удаляет файлы старой базы.
    /// </summary>
    private static void DeleteLegacyDatabaseFiles(string legacyPath)
    {
        foreach (var path in new[]
        {
            legacyPath,
            legacyPath + "-log"
        })
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    /// <summary>
    /// Создаёт пустую зашифрованную базу.
    /// </summary>
    private static void CreateEmptyEncryptedDatabase(
        string path,
        string password)
    {
        using var database = new LiteDatabase(new ConnectionString
        {
            Filename = path,
            Password = password
        });

        _ = database.GetCollection<Chat>(ChatsCollectionName);
    }

    /// <summary>
    /// Проверяет доступность и целостность зашифрованной базы.
    /// </summary>
    private static void VerifyEncryptedDatabase(
        string path,
        string password,
        IReadOnlyList<Chat>? expectedChats)
    {
        using var database = new LiteDatabase(new ConnectionString
        {
            Filename = path,
            Password = password
        });

        if (expectedChats is null)
        {
            _ = database
                .GetCollection<Chat>(ChatsCollectionName)
                .Count();

            return;
        }

        var actualChats = database
            .GetCollection<Chat>(ChatsCollectionName)
            .FindAll()
            .ToList();

        var expectedFingerprint = ComputeChatsFingerprint(expectedChats);
        var actualFingerprint = ComputeChatsFingerprint(actualChats);

        if (!CryptographicOperations.FixedTimeEquals(
            expectedFingerprint,
            actualFingerprint))
        {
            throw new InvalidDataException(
                "Проверка миграции не пройдена: содержимое зашифрованной базы не совпадает с исходной историей.");
        }
    }

    /// <summary>
    /// Вычисляет контрольную сумму содержимого чатов.
    /// </summary>
    private static byte[] ComputeChatsFingerprint(IEnumerable<Chat> chats)
    {
        var builder = new StringBuilder();

        foreach (var chat in chats.OrderBy(item => item.Id))
        {
            AppendFingerprintValue(builder, chat.Id.ToString("N"));
            AppendFingerprintValue(builder, chat.Title);
            AppendFingerprintValue(
                builder,
                ((int)chat.Provider).ToString(
                    System.Globalization.CultureInfo.InvariantCulture));

            AppendFingerprintValue(builder, chat.ModelId);

            AppendFingerprintValue(
                builder,
                chat.CreatedAt.ToUniversalTime().Ticks.ToString(
                    System.Globalization.CultureInfo.InvariantCulture));

            AppendFingerprintValue(
                builder,
                chat.UpdatedAt.ToUniversalTime().Ticks.ToString(
                    System.Globalization.CultureInfo.InvariantCulture));

            AppendFingerprintValue(
                builder,
                chat.Messages.Count.ToString(
                    System.Globalization.CultureInfo.InvariantCulture));

            foreach (var message in chat.Messages)
            {
                AppendFingerprintValue(builder, message.Id.ToString("N"));
                AppendFingerprintValue(builder, message.ChatId.ToString("N"));

                AppendFingerprintValue(
                    builder,
                    ((int)message.Role).ToString(
                        System.Globalization.CultureInfo.InvariantCulture));

                AppendFingerprintValue(builder, message.Text);
                AppendFingerprintValue(builder, message.ReasoningText);

                AppendFingerprintValue(
                    builder,
                    message.CreatedAt.ToUniversalTime().Ticks.ToString(
                        System.Globalization.CultureInfo.InvariantCulture));

                AppendFingerprintValue(
                    builder,
                    message.Attachments.Count.ToString(
                        System.Globalization.CultureInfo.InvariantCulture));

                foreach (var attachment in message.Attachments)
                {
                    AppendFingerprintValue(builder, attachment.FileName);
                    AppendFingerprintValue(builder, attachment.Content);

                    AppendFingerprintValue(
                        builder,
                        attachment.SizeBytes.ToString(
                            System.Globalization.CultureInfo.InvariantCulture));
                }
            }
        }

        return SHA256.HashData(
            Encoding.UTF8.GetBytes(builder.ToString()));
    }

    /// <summary>
    /// Добавляет значение в буфер контрольной суммы.
    /// </summary>
    private static void AppendFingerprintValue(
        StringBuilder builder,
        string? value)
    {
        value ??= string.Empty;

        builder.Append(
            value.Length.ToString(
                System.Globalization.CultureInfo.InvariantCulture));

        builder.Append(':');
        builder.Append(value);
        builder.Append('|');
    }
    #endregion
}