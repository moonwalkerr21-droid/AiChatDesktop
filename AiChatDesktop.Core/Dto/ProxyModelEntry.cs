using System.Text.Json.Serialization;

namespace AiChatDesktop.Core.Dto
{
	/// <summary>
	/// Одна запись модели из каталога ProxyAPI.
	/// </summary>
	public class ProxyModelEntry
	{
		/// <summary>
		/// Идентификатор модели.
		/// </summary>
		[JsonPropertyName("id")]
		public string Id
		{
			get;
			set;
		} = string.Empty;

		/// <summary>
		/// Вендор-владелец модели.
		/// </summary>
		[JsonPropertyName("owned_by")]
		public string? OwnedBy
		{
			get;
			set;
		}
	}
}
