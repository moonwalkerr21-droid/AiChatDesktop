namespace AiChatDesktop.Core.Enums
{
	/// <summary>
	/// Способ хранения API-ключа в пользовательском settings.json.
	/// </summary>
	public enum SecretStorageMode
	{
		/// <summary>
		/// Рекомендуемый режим: Windows DPAPI для текущей учётной записи.
		/// </summary>
		DpapiCurrentUser = 0,

		/// <summary>
		/// Открытый текст. Только для осознанно выбранного переносимого сценария.
		/// </summary>
		PortablePlainText = 1
	}
}
