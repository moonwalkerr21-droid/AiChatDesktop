using AiChatDesktop.Core.Enums;

namespace AiChatDesktop.Storage.Persistence;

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

	public ApiSourceType ApiSource
	{
		get;
		set;
	} = ApiSourceType.CustomApi;
	public ProviderType CustomApiFormat
	{
		get;
		set;
	} = ProviderType.OpenAiCompatible;
	public string ApiKey
	{
		get;
		set;
	} = string.Empty;
	public string BaseUrl
	{
		get;
		set;
	} = string.Empty;
	public string SystemPrompt
	{
		get;
		set;
	} = string.Empty;
	public SecretStorageMode? SecretStorageMode
	{
		get;
		set;
	}
	public string? ApiKeyProtection
	{
		get;
		set;
	}
	#endregion
}
