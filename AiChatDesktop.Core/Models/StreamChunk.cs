using AiChatDesktop.Core.Enums;

namespace AiChatDesktop.Core.Models
{
	/// <summary>
	/// Фрагмент стриминга.
	/// </summary>
	public class StreamChunk
	{
		/// <summary>
		/// Определяет вид полученного фрагмента.
		/// </summary>
		public StreamChunkType Type
		{
			get;
			set;
		}

		/// <summary>
		/// Содержит текст фрагмента ответа или размышлений.
		/// </summary>
		public string Text
		{
			get;
			set;
		} = string.Empty;

		/// <summary>
		/// Входные токены с учётом кеша.
		/// </summary>
		public long? InputTokens
		{
			get;
			set;
		}

		/// <summary>
		/// Сгенерированные токены.
		/// </summary>
		public long? OutputTokens
		{
			get;
			set;
		}
	}
}
