using System.Globalization;
using System.Windows.Data;
using AiChatDesktop.Core.Enums;

namespace AiChatDesktop.Converters
{
	/// <summary>
	/// Конвертер перечислений для отображения в пользовательском интерфейсе.
	/// </summary>
	public class EnumDisplayConverter : IValueConverter
	{
		/// <inheritdoc />
		public object Convert(
			object value,
			Type targetType,
			object parameter,
			CultureInfo culture
		)
		{
			return value switch
			{
				ApiSourceType.CustomApi => "Свой API",
				ApiSourceType.ProxyApi => "ProxyAPI (российский шлюз)",
				ProviderType.Anthropic => "Anthropic Messages API",
				ProviderType.OpenAiCompatible => "OpenAI-совместимый API",
				SecretStorageMode.DpapiCurrentUser => "Windows DPAPI (рекомендуется)",
				SecretStorageMode.PortablePlainText => "Открытый текст (только API-ключ)",
				_ => value?.ToString() ?? string.Empty
			};
		}

		/// <inheritdoc />
		public object ConvertBack(
			object value,
			Type targetType,
			object parameter,
			CultureInfo culture
		)
		{
			throw new NotSupportedException();
		}
	}
}
