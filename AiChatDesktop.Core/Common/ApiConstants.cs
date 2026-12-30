namespace AiChatDesktop.Core.Common
{
	/// <summary>
	/// Общие константы приложения.
	/// </summary>
	public static class ApiConstants
	{
		/// <summary>
		/// Базовый URL шлюза ProxyAPI.
		/// </summary>
		public const string ProxyApiBaseUrl = "https://api.proxyapi.ru";

		/// <summary>
		/// Путь к каталогу моделей ProxyAPI.
		/// </summary>
		public const string ProxyApiModelsPath = "/v1/models";

		/// <summary>
		/// Заголовок авторизации (Bearer).
		/// </summary>
		public const string AuthorizationHeader = "Authorization";

		/// <summary>
		/// Префикс Bearer-токена.
		/// </summary>
		public const string BearerPrefix = "Bearer ";
	}
}
