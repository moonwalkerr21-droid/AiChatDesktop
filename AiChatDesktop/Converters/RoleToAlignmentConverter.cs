using System.Globalization;
using System.Windows;
using System.Windows.Data;
using AiChatDesktop.Core.Enums;

namespace AiChatDesktop.Converters
{
	/// <summary>
	/// Конвертер роли отправителя в горизонтальное выравнивание элемента.
	/// </summary>
	public class RoleToAlignmentConverter : IValueConverter
	{
		/// <inheritdoc />
		/// <inheritdoc />
		public object Convert(
			object value,
			Type targetType,
			object parameter,
			CultureInfo culture
		)
		{
			if (value is MessageRole role && role == MessageRole.User)
			{
				return HorizontalAlignment.Right;
			}

			return HorizontalAlignment.Stretch;
		}

		/// <inheritdoc />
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
