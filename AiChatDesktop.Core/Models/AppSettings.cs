using System.Text.Json.Serialization;
using AiChatDesktop.Core.Enums;

namespace AiChatDesktop.Core.Models
{
	/// <summary>
	/// Настройки приложения.
	/// </summary>
	public class AppSettings : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
	{
		#region Data
		#region Fields
		private string _profileName = "Основной";
		#endregion
		#endregion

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
			get => _profileName;
			set => SetProperty(ref _profileName, value);
		}

		/// <summary>
		/// Источник API.
		/// </summary>
		public ApiSourceType ApiSource
		{
			get;
			set;
		} = ApiSourceType.CustomApi;

		/// <summary>
		/// Формат API, используемый в режиме «Свой API».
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
		/// Базовый URL API-шлюза.
		/// </summary>
		public string BaseUrl
		{
			get;
			set;
		} = string.Empty;

		/// <summary>
		/// API-ключ в памяти приложения.
		/// </summary>
		public string ApiKey
		{
			get;
			set;
		} = string.Empty;

		/// <summary>
		/// Системный промпт, передаваемый в каждом запросе.
		/// </summary>
		public string SystemPrompt
		{
			get;
			set;
		} = string.Empty;

		/// <summary>
		/// Режим защиты API-ключа при сохранении.
		/// </summary>
		public SecretStorageMode SecretStorageMode
		{
			get;
			set;
		} = SecretStorageMode.DpapiCurrentUser;

		/// <summary>
		/// Временное предупреждение о невозможности расшифровать ключ; не сохраняется.
		/// </summary>
		[JsonIgnore]
		public string? ApiKeyWarning
		{
			get;
			set;
		}
		#endregion
	}
}
