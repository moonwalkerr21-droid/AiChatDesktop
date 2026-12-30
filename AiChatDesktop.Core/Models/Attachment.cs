using System.Text.Json.Serialization;
using LiteDB;

namespace AiChatDesktop.Core.Models
{
	/// <summary>
	/// Вложение сообщения. Бинарные данные хранятся отдельно от документа чата.
	/// </summary>
	public class Attachment
	{
		#region Data
		#region Consts
		/// <summary>
		/// Задаёт предельный размер обработанного изображения в байтах.
		/// </summary>
		public const int MaxImageBytes = 5 * 1024 * 1024;
		#endregion
		#endregion

		#region Properties
		/// <summary>
		/// Имя файла.
		/// </summary>
		public string FileName
		{
			get;
			set;
		} = string.Empty;

		/// <summary>
		/// Содержимое текстового файла.
		/// </summary>
		public string Content
		{
			get;
			set;
		} = string.Empty;

		/// <summary>
		/// Размер файла в байтах.
		/// </summary>
		public long SizeBytes
		{
			get;
			set;
		}

		/// <summary>
		/// Идентификатор изображения в файловом хранилище LiteDB.
		/// </summary>
		public Guid? ImageId
		{
			get;
			set;
		}

		/// <summary>
		/// MIME-тип изображения.
		/// </summary>
		public string? MediaType
		{
			get;
			set;
		}

		/// <summary>
		/// Возвращает признак того, что вложение является изображением.
		/// </summary>
		[BsonIgnore]
		[JsonIgnore]
		public bool IsImage => ImageId.HasValue;

		/// <summary>
		/// Подготовленные бинарные данные до сохранения изображения в базе.
		/// </summary>
		[BsonIgnore]
		[JsonIgnore]
		public byte[]? PendingImage
		{
			get;
			internal set;
		}
		#endregion
	}
}
