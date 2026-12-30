using System.Globalization;
using System.Windows;
using System.Windows.Data;
using AiChatDesktop.Core.Enums;

namespace AiChatDesktop.Converters
{
	/// <summary>
	/// Конвертер роли отправителя в выравнивание текста.
	/// </summary>
	public class RoleToTextAlignmentConverter : IValueConverter
	{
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
				return TextAlignment.Right;
			}
			return TextAlignment.Left;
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
