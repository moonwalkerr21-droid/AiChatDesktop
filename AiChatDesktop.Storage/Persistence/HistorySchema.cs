using LiteDB;

namespace AiChatDesktop.Storage.Persistence
{
	/// <summary>
	/// Переносит встроенные сообщения в отдельную коллекцию, сохраняя исходный BSON.
	/// </summary>
	internal static class HistorySchema
	{
		#region Data
		#region Consts
		internal const int Version = 2;

		internal const string Messages = "chat_messages";
		#endregion
		#endregion

		#region Public
		/// <summary>
		/// Обновляет каждый чат атомарно. Прерванный перенос можно продолжить.
		/// </summary>
		internal static void Upgrade(LiteDatabase database)
		{
			if (database.UserVersion > Version)
			{
				throw new InvalidDataException("База создана более новой версией приложения.");
			}

			var rows = database.GetCollection(Messages);
			rows.EnsureIndex("ChatId");

			if (database.UserVersion == Version)
			{
				return;
			}

			var chats = database.GetCollection(ChatDatabase.CollectionName);
			var ids = chats.FindAll().Select(item => item["_id"]).ToArray();

			foreach (var id in ids)
			{
				var header = chats.FindById(id);
				if (!header.ContainsKey("Messages"))
				{
					continue;
				}

				if (!id.IsGuid || !header["Messages"].IsArray || !database.BeginTrans())
				{
					throw new InvalidDataException("Не удалось начать перенос истории.");
				}

				try
				{
					var messages = header["Messages"].AsArray;

					for (var index = 0; index < messages.Count; index++)
					{
						var message = messages[index].AsDocument;
						if (message == null)
						{
							throw new InvalidDataException("Повреждено сообщение.");
						}

						rows.Insert(Row(id.AsGuid, index, message));
					}

					header.Remove("Messages");

					if (!chats.Update(header)
						|| rows.Count(Query.EQ("ChatId", id)) != messages.Count
						|| !database.Commit())
					{
						throw new InvalidDataException("Не удалось подтвердить перенос чата.");
					}
				}
				catch
				{
					database.Rollback();
					throw;
				}
			}

			database.UserVersion = Version;
			database.Checkpoint();
		}

		/// <summary>
		/// Формирует ключ из идентификатора чата и позиции сообщения.
		/// </summary>
		internal static BsonDocument Row(
			Guid chatId,
			int position,
			BsonDocument message
		)
		{
			return new BsonDocument
			{
				["_id"] = Key(chatId, position),
				["ChatId"] = chatId,
				["Position"] = position,
				["Message"] = message
			};
		}

		/// <summary>
		/// Возвращает лексикографически упорядоченный ключ сообщения.
		/// </summary>
		internal static string Key(
			Guid chatId,
			int position
		)
		{
			return $"{chatId:N}/{position:D10}";
		}
		#endregion
	}
}
