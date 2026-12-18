using AiChatDesktop.Models.Enums;
using System.Globalization;
using System.Windows.Data;

namespace AiChatDesktop.Converters;

/// <summary>
/// Конвертер для <see cref="ApiSourceType"/> и <see cref="ProviderType"/>
/// </summary>
public class EnumDisplayConverter : IValueConverter
{
	/// <inheritdoc />
	public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
	{
		return value switch
		{
			ApiSourceType.CustomApi => "Свой API",
			ApiSourceType.ProxyApi => "ProxyAPI (российский шлюз)",
			ProviderType.Anthropic => "Anthropic Messages API",
			ProviderType.OpenAiCompatible => "OpenAI-совместимый API",
			_ => value?.ToString() ?? string.Empty
		};
	}

	/// <inheritdoc />
	public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
	{
		throw new NotSupportedException();
	}
}