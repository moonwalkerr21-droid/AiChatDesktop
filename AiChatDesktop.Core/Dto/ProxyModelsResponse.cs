using System.Text.Json.Serialization;

namespace AiChatDesktop.Core.Dto
{
	/// <summary>
	/// Ответ каталога моделей от ProxyAPI на запрос моделей из каталога.
	/// </summary>
	public class ProxyModelsResponse
	{
		/// <summary>
		/// Массив описаний моделей.
		/// </summary>
		[JsonPropertyName("data")]
		public List<ProxyModelEntry>? Data
		{
			get;
			set;
		}
	}
}
