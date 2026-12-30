using AiChatDesktop.Core.Enums;

namespace AiChatDesktop.Application.Services
{
	/// <summary>
	/// Содержит правила поддержки моделей и вендоров ProxyAPI.
	/// </summary>
	public static class ProxyApiModelSupport
	{
		#region Data
		#region Fields
		private static readonly HashSet<string> _supportedVendors = new(StringComparer.OrdinalIgnoreCase)
		{
			"anthropic",
			"openai",
			"deepseek"
		};
		#endregion
		#endregion

		#region Public
		/// <summary>
		/// Проверяет, поддерживается ли указанный вендор приложением.
		/// </summary>
		/// <param name="vendor">Идентификатор вендора.</param>
		/// <returns><see langword="true" />, если вендор поддерживается.</returns>
		public static bool IsSupportedVendor(string? vendor)
		{
			return !string.IsNullOrWhiteSpace(vendor)
				&& _supportedVendors.Contains(vendor.Trim());
		}

		/// <summary>
		/// Проверяет совместимость модели и формата API с ProxyAPI.
		/// </summary>
		/// <param name="modelId">Идентификатор модели.</param>
		/// <param name="provider">Формат API сохранённого чата.</param>
		/// <param name="errorMessage">Описание ошибки совместимости.</param>
		/// <returns><see langword="true" />, если модель совместима.</returns>
		public static bool TryValidateModel(
			string modelId,
			ProviderType provider,
			out string errorMessage
		)
		{
			errorMessage = string.Empty;

			if (string.IsNullOrWhiteSpace(modelId))
			{
				errorMessage = "У чата отсутствует идентификатор модели.";
				return false;
			}

			var separatorIndex = modelId.IndexOf('/');
			if (separatorIndex < 0)
			{
				return true;
			}

			if (separatorIndex == 0)
			{
				errorMessage = "Идентификатор модели содержит некорректный вендор.";
				return false;
			}

			var vendor = modelId[..separatorIndex].Trim();

			if (!IsSupportedVendor(vendor))
			{
				errorMessage = $"Модель '{modelId}' относится к вендору '{vendor}', который не поддерживается приложением через ProxyAPI. "
					+ "Поддерживаются Anthropic, OpenAI и DeepSeek. Создайте новый чат с поддерживаемой моделью.";

				return false;
			}

			var expectedProvider = vendor.Equals("anthropic", StringComparison.OrdinalIgnoreCase)
				? ProviderType.Anthropic
				: ProviderType.OpenAiCompatible;

			if (provider != expectedProvider)
			{
				errorMessage = $"Модель '{modelId}' несовместима с сохранённым форматом API чата. Создайте новый чат с этой моделью.";

				return false;
			}

			return true;
		}
		#endregion
	}
}
