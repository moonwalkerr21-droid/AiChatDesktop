using AiChatDesktop.Core.Exceptions;
using AiChatDesktop.Core.Interfaces;
using AiChatDesktop.Core.Models;
using AiChatDesktop.Storage.Persistence;
using LiteDB;

namespace AiChatDesktop.Storage.Services
{
	/// <summary>
	/// Сохраняет историю и изображения в одной транзакции LiteDB.
	/// </summary>
	public sealed class ChatStorageService : IChatStorageService, IDisposable
	{
		#region Data
		#region Fields
		private readonly object _gate = new();

		private readonly LiteDatabase _database;

		private readonly ILiteCollection<BsonDocument> _messages;

		private readonly ILiteCollection<Chat> _chats;

		private readonly ILiteStorage<string> _images;
		#endregion
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует локальное хранилище чатов.
		/// </summary>
		public ChatStorageService()
			: this(ChatDatabase.Open(AppContext.BaseDirectory))
		{
		}

		internal ChatStorageService(LiteDatabase database)
		{
			try
			{
				_database = database;
				HistorySchema.Upgrade(_database);
				_messages = _database.GetCollection(HistorySchema.Messages);

				_chats = _database.GetCollection<Chat>(
					ChatDatabase.CollectionName);

				_images = _database.FileStorage;

				_chats.EnsureIndex(chat => chat.UpdatedAt);
			}
			catch (Exception ex)
			{
				_database?.Dispose();

				throw new StorageException(
					"Не удалось открыть зашифрованную базу чатов. Сохраните chats.db.key и файлы базы.",
					ex);
			}
		}
		#endregion

		#region Private
		/// <summary>
		/// Формирует префикс файлового хранилища для указанного чата.
		/// </summary>
		private static string Prefix(Guid chatId)
		{
			return $"images/{chatId:N}/";
		}

		/// <summary>
		/// Сохраняет новые изображения и удаляет неиспользуемые.
		/// </summary>
		private void SynchronizeImages(
			Guid chatId,
			List<Attachment> images
		)
		{
			var prefix = Prefix(chatId);

			var stored = _images
				.Find(file => file.Id.StartsWith(prefix))
				.Select(file => file.Id)
				.ToHashSet(StringComparer.Ordinal);

			foreach (var group in images.GroupBy(image => image.ImageId!.Value))
			{
				var id = prefix + group.Key.ToString("N");

				if (stored.Remove(id))
				{
					continue;
				}

				var image = group.FirstOrDefault(
					item => item.PendingImage is not null);

				if (image?.PendingImage is not
					{
						Length: > 0 and <= Attachment.MaxImageBytes
					} bytes
					|| bytes.Length != image.SizeBytes
					|| image.MediaType is not ("image/png" or "image/jpeg"))
				{
					throw new InvalidDataException(
						"Отсутствуют данные изображения или нарушен формат.");
				}

				using (var stream = new MemoryStream(
					bytes,
					writable: false))
				{
					_images.Upload(
						id,
						image.FileName,
						stream);
				}
			}

			foreach (var id in stored)
			{
				_images.Delete(id);
			}
		}

		/// <summary>
		/// Выполняет операцию записи в рамках транзакции.
		/// </summary>
		private void Write(Action action)
		{
			lock (_gate)
			{
				WriteTransaction(action);
			}
		}

		/// <summary>
		/// Удаляет только изменённый хвост переписки по диапазону первичного ключа.
		/// </summary>
		private void RemoveTail(
			Guid chatId,
			int firstChanged
		)
		{
			_messages.DeleteMany(Query.Between(
				"_id",
				HistorySchema.Key(chatId, firstChanged),
				HistorySchema.Key(chatId, int.MaxValue)));
		}

		/// <summary>
		/// Подтверждает все изменения либо откатывает транзакцию.
		/// </summary>
		private void WriteTransaction(Action action)
		{
			if (!_database.BeginTrans())
			{
				throw new InvalidOperationException(
					"Транзакция уже открыта.");
			}

			try
			{
				action();

				if (!_database.Commit())
				{
					throw new InvalidOperationException(
						"Транзакция не завершена.");
				}
			}
			catch
			{
				_database.Rollback();

				throw;
			}
		}
		#endregion

		#region IChatStorageService members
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
				lock (_gate)
				{
					var chat = _chats.FindById(chatId);

					if (chat != null)
					{
						chat.Messages = _messages.Find(Query.EQ("ChatId", chatId))
							.OrderBy(row => row["Position"].AsInt32)
							.Select(row => BsonMapper.Global.ToObject<Message>(row["Message"].AsDocument))
							.ToList();
					}

					return chat;
				}
			}
			catch (Exception ex)
			{
				throw new StorageException(
					$"Не удалось загрузить чат {chatId}.",
					ex);
			}
		}

		/// <inheritdoc />
		public void SaveHeader(Chat chat)
		{
			Write(() =>
				{
					if (!_chats.Update(chat))
					{
						throw new InvalidOperationException("Чат не найден.");
					}
				});
		}

		/// <inheritdoc />
		public void SaveChat(
			Chat chat,
			int firstChanged = 0
		)
		{
			ArgumentNullException.ThrowIfNull(chat);

			if (firstChanged < 0 || firstChanged > chat.Messages.Count)
			{
				throw new ArgumentOutOfRangeException(nameof(firstChanged));
			}

			var previousTime = chat.UpdatedAt;

			var images = chat.Messages
				.SelectMany(message => message.Attachments)
				.Where(attachment => attachment.IsImage)
				.ToList();

			try
			{
				Write(() =>
					{
						chat.UpdatedAt = DateTime.UtcNow;

						_chats.Upsert(chat);

						if (firstChanged > 0 && !_messages.Exists(
							Query.EQ("_id", HistorySchema.Key(chat.Id, firstChanged - 1))))
						{
							throw new InvalidDataException("В базе отсутствует предыдущая часть истории.");
						}

						RemoveTail(chat.Id, firstChanged);

						for (var i = firstChanged; i < chat.Messages.Count; i++)
						{
							var message = BsonMapper.Global.ToDocument(chat.Messages[i]);
							_messages.Insert(HistorySchema.Row(chat.Id, i, message));
						}

						SynchronizeImages(chat.Id, images);
					});
			}
			catch (Exception ex)
			{
				chat.UpdatedAt = previousTime;

				throw new StorageException(
					$"Не удалось сохранить чат {chat.Id}.",
					ex);
			}

			foreach (var image in images)
			{
				image.PendingImage = null;
			}
		}

		/// <inheritdoc />
		public void DeleteChat(Guid chatId)
		{
			try
			{
				Write(() =>
					{
						_chats.Delete(chatId);
						RemoveTail(chatId, 0);

						SynchronizeImages(chatId, []);
					});
			}
			catch (Exception ex)
			{
				throw new StorageException(
					$"Не удалось удалить чат {chatId}.",
					ex);
			}
		}

		/// <inheritdoc />
		public byte[] ReadImage(
			Guid chatId,
			Guid imageId
		)
		{
			try
			{
				var id = Prefix(chatId) + imageId.ToString("N");

				using (var stream = _images.OpenRead(id))
				{
					if (stream.Length is <= 0 or > Attachment.MaxImageBytes)
					{
						throw new InvalidDataException(
							"Некорректный размер изображения.");
					}

					var bytes = new byte[(int)stream.Length];

					stream.ReadExactly(bytes);

					return bytes;
				}
			}
			catch (Exception ex)
			{
				throw new StorageException(
					"Не удалось прочитать изображение из истории.",
					ex);
			}
		}
		#endregion

		#region IDisposable members
		/// <inheritdoc />
		public void Dispose()
		{
			_database.Dispose();
		}
		#endregion
	}
}
