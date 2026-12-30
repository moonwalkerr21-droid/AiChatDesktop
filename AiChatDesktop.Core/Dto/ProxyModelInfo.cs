using AiChatDesktop.Core.Enums;

namespace AiChatDesktop.Core.Dto
{
	/// <summary>
	/// Информация о модели, полученная из каталога ProxyAPI.
	/// </summary>
	public class ProxyModelInfo
	{
		/// <summary>
		/// Идентификатор модели, который отправляется в API.
		/// </summary>
		public string CatalogId
		{
			get;
			set;
		} = string.Empty;

		/// <summary>
		/// Отображаемое в UI название модели.
		/// </summary>
		public string DisplayName
		{
			get;
			set;
		} = string.Empty;

		/// <summary>
		/// Провайдер-вендор из каталога.
		/// </summary>
		public string Provider
		{
			get;
			set;
		} = string.Empty;

		/// <summary>
		/// Формат API для данного провайдера.
		/// </summary>
		public ProviderType ApiFormat
		{
			get;
			set;
		}
	}
}
