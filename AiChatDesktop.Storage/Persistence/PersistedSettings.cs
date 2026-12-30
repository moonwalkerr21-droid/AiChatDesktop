using AiChatDesktop.Core.Enums;

namespace AiChatDesktop.Storage.Persistence
{
	/// <summary>
	/// Настройки профиля на диске.
	/// </summary>
	internal sealed class PersistedSettings
	{
		#region Properties
		/// <summary>
		/// Стабильный идентификатор профиля. Пустой GUID соответствует исходным настройкам.
		/// </summary>
		public Guid ProfileId
		{
			get;
			set;
		}

		/// <summary>
		/// Название подключения.
		/// </summary>
		public string ProfileName
		{
			get;
			set;
		} = "Основной";

		/// <summary>
		/// Остальные профили без повторения активного подключения.
		/// </summary>
		public List<PersistedSettings>? OtherProfiles
		{
			get;
			set;
		}

		/// <summary>
		/// Задаёт источник API.
		/// </summary>
		public ApiSourceType ApiSource
		{
			get;
			set;
		} = ApiSourceType.CustomApi;

		/// <summary>
		/// Определяет формат запросов к собственному API.
		/// </summary>
		public ProviderType CustomApiFormat
		{
			get;
			set;
		} = ProviderType.OpenAiCompatible;

		/// <summary>
		/// Разрешает пробную отправку изображений моделям вне списка профиля.
		/// </summary>
		public bool AllowUnlistedVision
		{
			get;
			set;
		}

		/// <summary>
		/// Показывает переключатель поиска для моделей без подтверждённого правила.
		/// </summary>
		public bool AllowUnlistedWebSearch
		{
			get;
			set;
		}

		/// <summary>
		/// Хранит сохранённое представление API-ключа.
		/// </summary>
		public string ApiKey
		{
			get;
			set;
		} = string.Empty;

		/// <summary>
		/// Задаёт базовый адрес сервера.
		/// </summary>
		public string BaseUrl
		{
			get;
			set;
		} = string.Empty;

		/// <summary>
		/// Задаёт системную инструкцию.
		/// </summary>
		public string SystemPrompt
		{
			get;
			set;
		} = string.Empty;

		/// <summary>
		/// Определяет способ хранения секрета.
		/// </summary>
		public SecretStorageMode? SecretStorageMode
		{
			get;
			set;
		}

		/// <summary>
		/// Указывает формат защиты сохранённого ключа.
		/// </summary>
		public string? ApiKeyProtection
		{
			get;
			set;
		}
		#endregion
	}
}
