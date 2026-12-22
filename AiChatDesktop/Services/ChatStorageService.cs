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
/// Локальное хранилище чатов. Новая база LiteDB всегда создаётся с AES-шифрованием.
/// Старый chats.db без шифрования однократно мигрирует в chats.encrypted.db.
/// </summary>
public class ChatStorageService : IChatStorageService, IDisposable
{
	private const string LegacyDatabaseFileName = "chats.db";
	private const string EncryptedDatabaseFileName = "chats.encrypted.db";
	private const string DatabaseKeyFileName = "chats.db.key";
	private const string ChatsCollectionName = "chats";

	private readonly LiteDatabase _database;
	private readonly ILiteCollection<Chat> _chats;

	/// <summary>Открывает или создаёт зашифрованную локальную базу данных.</summary>
	public ChatStorageService()
	{
		var directory = AppContext.BaseDirectory;
		var legacyPath = Path.Combine(directory, LegacyDatabaseFileName);
		var encryptedPath = Path.Combine(directory, EncryptedDatabaseFileName);
		var keyPath = Path.Combine(directory, DatabaseKeyFileName);

		try
		{
			var password = LoadOrCreateDatabasePassword(keyPath, encryptedPath);
			EnsureEncryptedDatabase(legacyPath, encryptedPath, password);

			_database = new LiteDatabase(new ConnectionString
			{
				Filename = encryptedPath,
				Password = password
			});

			_chats = _database.GetCollection<Chat>(ChatsCollectionName);
		}
		catch (Exception ex)
		{
			throw new StorageException(
				"Не удалось открыть зашифрованную базу чатов. Не удаляйте chats.db.key и не переносите зашифрованную базу без резервного способа восстановления.",
				ex);
		}
	}

	private static string LoadOrCreateDatabasePassword(string keyPath, string encryptedDatabasePath)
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

		var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
		AtomicFile.WriteAllText(keyPath, WindowsDpapi.ProtectString(password));
		return password;
	}

	private static void EnsureEncryptedDatabase(
		string legacyPath,
		string encryptedPath,
		string password)
	{
		var legacyLogPath = legacyPath + "-log";

		if (File.Exists(encryptedPath))
		{
			// Проверяем существующий encrypted-файл прежде, чем удалять legacy-копию.
			VerifyEncryptedDatabase(encryptedPath, password, expectedChats: null);

			// Убираем как основной plaintext-файл, так и возможный журнал LiteDB.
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

			CreateEmptyEncryptedDatabase(encryptedPath, password);
			VerifyEncryptedDatabase(encryptedPath, password, expectedChats: Array.Empty<Chat>());
			return;
		}

		MigrateLegacyDatabase(legacyPath, encryptedPath, password);
	}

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
				var targetChats = encryptedDatabase.GetCollection<Chat>(ChatsCollectionName);
				foreach (var chat in chats)
				{
					targetChats.Upsert(chat);
				}
			}

			VerifyEncryptedDatabase(temporaryPath, password, chats);

			// Оба пути находятся в одном каталоге/томе: публикация готовой базы
			// выполняется переименованием только после успешной проверки.
			File.Move(temporaryPath, encryptedPath);

			// Удаляем исходную незашифрованную БД и журнал только после проверки новой.
			// Это логическое удаление; физическое стирание блоков SSD не гарантируется.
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
				// Не маскируем причину неудавшейся миграции.
			}
		}
	}

	private static void DeleteLegacyDatabaseFiles(string legacyPath)
	{
		foreach (var path in new[] { legacyPath, legacyPath + "-log" })
		{
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
	}

	private static void CreateEmptyEncryptedDatabase(string path, string password)
	{
		using var database = new LiteDatabase(new ConnectionString
		{
			Filename = path,
			Password = password
		});

		_ = database.GetCollection<Chat>(ChatsCollectionName);
	}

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
			_ = database.GetCollection<Chat>(ChatsCollectionName).Count();
			return;
		}

		var actualChats = database.GetCollection<Chat>(ChatsCollectionName).FindAll().ToList();
		var expectedFingerprint = ComputeChatsFingerprint(expectedChats);
		var actualFingerprint = ComputeChatsFingerprint(actualChats);

		if (!CryptographicOperations.FixedTimeEquals(expectedFingerprint, actualFingerprint))
		{
			throw new InvalidDataException(
				"Проверка миграции не пройдена: содержимое зашифрованной базы не совпадает с исходной историей.");
		}
	}

	private static byte[] ComputeChatsFingerprint(IEnumerable<Chat> chats)
	{
		var builder = new StringBuilder();

		foreach (var chat in chats.OrderBy(item => item.Id))
		{
			AppendFingerprintValue(builder, chat.Id.ToString("N"));
			AppendFingerprintValue(builder, chat.Title);
			AppendFingerprintValue(builder, ((int)chat.Provider).ToString(System.Globalization.CultureInfo.InvariantCulture));
			AppendFingerprintValue(builder, chat.ModelId);
			AppendFingerprintValue(builder, chat.CreatedAt.ToUniversalTime().Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture));
			AppendFingerprintValue(builder, chat.UpdatedAt.ToUniversalTime().Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture));
			AppendFingerprintValue(builder, chat.Messages.Count.ToString(System.Globalization.CultureInfo.InvariantCulture));

			foreach (var message in chat.Messages)
			{
				AppendFingerprintValue(builder, message.Id.ToString("N"));
				AppendFingerprintValue(builder, message.ChatId.ToString("N"));
				AppendFingerprintValue(builder, ((int)message.Role).ToString(System.Globalization.CultureInfo.InvariantCulture));
				AppendFingerprintValue(builder, message.Text);
				AppendFingerprintValue(builder, message.ReasoningText);
				AppendFingerprintValue(builder, message.CreatedAt.ToUniversalTime().Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture));
				AppendFingerprintValue(builder, message.Attachments.Count.ToString(System.Globalization.CultureInfo.InvariantCulture));

				foreach (var attachment in message.Attachments)
				{
					AppendFingerprintValue(builder, attachment.FileName);
					AppendFingerprintValue(builder, attachment.Content);
					AppendFingerprintValue(builder, attachment.SizeBytes.ToString(System.Globalization.CultureInfo.InvariantCulture));
				}
			}
		}

		return SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()));
	}

	private static void AppendFingerprintValue(StringBuilder builder, string? value)
	{
		value ??= string.Empty;
		builder.Append(value.Length.ToString(System.Globalization.CultureInfo.InvariantCulture));
		builder.Append(':');
		builder.Append(value);
		builder.Append('|');
	}

	/// <inheritdoc />
	public IReadOnlyList<Chat> GetAllChats()
	{
		try
		{
			return _chats.FindAll().OrderByDescending(chat => chat.UpdatedAt).ToList();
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
		ArgumentNullException.ThrowIfNull(chat);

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

	/// <summary>Освобождает ресурсы LiteDB.</summary>
	public void Dispose() => _database.Dispose();
}