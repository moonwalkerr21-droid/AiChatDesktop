using System.Security.Cryptography;
using AiChatDesktop.Core.Common;
using AiChatDesktop.Storage.Security;
using LiteDB;

namespace AiChatDesktop.Storage.Persistence
{
	/// <summary>
	/// Открытие зашифрованной базы и перенос старой истории.
	/// </summary>
	internal static class ChatDatabase
	{
		#region Data
		#region Consts
		internal const string CollectionName = "chats";
		#endregion
		#endregion

		#region Public
		/// <summary>
		/// Открывает зашифрованную базу чатов.
		/// </summary>
		/// <param name="directory">Каталог расположения приложения.</param>
		/// <returns>Экземпляр базы данных.</returns>
		internal static LiteDatabase Open(string directory)
		{
			var path = Path.Combine(directory, "chats.encrypted.db");
			var legacy = Path.Combine(directory, "chats.db");
			var key = Path.Combine(directory, "chats.db.key");

			if (!File.Exists(path) && HasLog(path))
			{
				throw new InvalidDataException(
					"Найден журнал без зашифрованной базы.");
			}

			if (!File.Exists(path)
				&& !File.Exists(legacy)
				&& HasLog(legacy))
			{
				throw new InvalidDataException(
					"Найден журнал без chats.db.");
			}

			var password = GetPassword(path, key);

			if (!File.Exists(path) && File.Exists(legacy))
			{
				Migrate(legacy, path, password);
			}

			if (File.Exists(path))
			{
				bool backupNeeded;

				using (var current = Connect(path, password))
				{
					backupNeeded = current.UserVersion < HistorySchema.Version;
					if (backupNeeded)
					{
						current.Checkpoint();
					}
				}

				if (backupNeeded)
				{
					var backup = path + ".before-v2-" + Guid.NewGuid().ToString("N") + ".bak";
					File.Copy(path, backup);
				}
			}

			return Connect(path, password);
		}
		#endregion

		#region Private
		/// <summary>
		/// Формирует путь к журналу транзакций LiteDB.
		/// </summary>
		private static string LogPath(string path)
		{
			return Path.Combine(
				Path.GetDirectoryName(path)!,
				Path.GetFileNameWithoutExtension(path)
				+ "-log"
				+ Path.GetExtension(path));
		}

		/// <summary>
		/// Проверяет наличие журнала транзакций.
		/// </summary>
		private static bool HasLog(string path)
		{
			return File.Exists(LogPath(path))
				|| File.Exists(path + "-log");
		}

		/// <summary>
		/// Создаёт подключение к зашифрованной базе.
		/// </summary>
		private static LiteDatabase Connect(
			string path,
			string password
		)
		{
			return new LiteDatabase(new ConnectionString
				{
					Filename = path,
					Password = password
				});
		}

		/// <summary>
		/// Загружает существующий пароль базы или создаёт новый.
		/// </summary>
		private static string GetPassword(
			string path,
			string key
		)
		{
			if (File.Exists(key))
			{
				var password = WindowsDpapi.UnprotectString(
					File.ReadAllText(key).Trim());

				if (string.IsNullOrWhiteSpace(password))
				{
					throw new InvalidDataException(
						"Пароль базы пуст.");
				}

				return password;
			}

			if (File.Exists(path))
			{
				throw new InvalidOperationException(
					"Отсутствует chats.db.key.");
			}

			var value = Convert.ToHexString(
				RandomNumberGenerator.GetBytes(32));

			AtomicFile.WriteAllText(
				key,
				WindowsDpapi.ProtectString(value));

			return value;
		}

		/// <summary>
		/// Переносит содержимое старой базы в зашифрованную.
		/// </summary>
		private static void Migrate(
			string legacy,
			string path,
			string password
		)
		{
			var temp = path
				+ "."
				+ Guid.NewGuid().ToString("N")
				+ ".tmp";

			try
			{
				using (var source = new LiteDatabase(legacy))
				{
					var original = source.GetCollection(CollectionName);

					using (var destination = Connect(temp, password))
					{
						var copy = destination.GetCollection(CollectionName);

						foreach (var document in original.FindAll())
						{
							copy.Insert(document);
						}

						foreach (var image in source.FileStorage.FindAll())
						{
							using (var stream = source.FileStorage.OpenRead(image.Id))
							{
								destination.FileStorage.Upload(
									image.Id,
									image.Filename,
									stream);

								if (destination.FileStorage.FindById(image.Id)?.Length != image.Length)
								{
									throw new InvalidDataException("Проверка вложения не пройдена.");
								}
							}
						}

						destination.Checkpoint();
					}

					using (var check = Connect(temp, password))
					{
						Verify(
							original,
							check.GetCollection(CollectionName));
					}
				}

				File.Move(temp, path);

				File.Delete(legacy);
			}
			finally
			{
				File.Delete(temp);
				File.Delete(LogPath(temp));
			}
		}

		/// <summary>
		/// Проверяет соответствие исходных и перенесённых документов.
		/// </summary>
		private static void Verify(
			ILiteCollection<BsonDocument> original,
			ILiteCollection<BsonDocument> copy
		)
		{
			if (original.Count() != copy.Count())
			{
				throw new InvalidDataException(
					"Не совпадает количество чатов.");
			}

			foreach (var document in original.FindAll())
			{
				var saved = copy.FindById(document["_id"]);

				if (saved is null
					|| !BsonSerializer.Serialize(document)
					.AsSpan()
					.SequenceEqual(BsonSerializer.Serialize(saved)))
				{
					throw new InvalidDataException(
						"Проверка переноса истории не пройдена.");
				}
			}
		}
		#endregion
	}
}
