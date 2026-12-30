namespace AiChatDesktop.Providers.Networking
{
	/// <summary>
	/// Проверяет и нормализует базовый адрес пользовательского API.
	/// </summary>
	public static class ApiBaseUrlValidator
	{
		#region Data
		#region Consts
		private const int MaximumBaseUrlLength = 2048;
		#endregion
		#endregion

		#region Public
		/// <summary>
		/// Проверяет базовый адрес API и удаляет завершающие косые черты.
		/// </summary>
		/// <param name="baseUrl">Базовый адрес API.</param>
		/// <param name="normalizedBaseUrl">Нормализованный адрес.</param>
		/// <param name="errorMessage">Описание ошибки.</param>
		public static bool TryNormalize(
			string? baseUrl,
			out string normalizedBaseUrl,
			out string errorMessage
		)
		{
			normalizedBaseUrl = string.Empty;
			errorMessage = string.Empty;

			if (string.IsNullOrWhiteSpace(baseUrl))
			{
				errorMessage = "Укажите базовый URL API.";
				return false;
			}

			var value = baseUrl.Trim();
			if (value.Length > MaximumBaseUrlLength)
			{
				errorMessage = "BaseUrl не должен быть длиннее 2048 символов.";
				return false;
			}

			if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
			{
				errorMessage = "Укажите корректный абсолютный BaseUrl, например https://api.example.com.";
				return false;
			}

			if (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
			{
				errorMessage = "BaseUrl должен использовать HTTPS или HTTP.";
				return false;
			}

			if (!string.IsNullOrEmpty(uri.UserInfo)
				|| !string.IsNullOrEmpty(uri.Query)
				|| !string.IsNullOrEmpty(uri.Fragment))
			{
				errorMessage = "BaseUrl не должен содержать логин, пароль, параметры запроса или фрагмент.";
				return false;
			}

			if (uri.Scheme == Uri.UriSchemeHttp && !uri.IsLoopback)
			{
				errorMessage = "Для удалённых серверов требуется HTTPS. HTTP разрешён только для localhost и loopback IP-адресов.";
				return false;
			}

			normalizedBaseUrl = uri.GetLeftPart(UriPartial.Path).TrimEnd('/');
			return true;
		}
		#endregion
	}
}
