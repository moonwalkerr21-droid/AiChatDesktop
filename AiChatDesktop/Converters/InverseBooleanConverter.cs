using System.Globalization;
using System.Windows.Data;

namespace AiChatDesktop.Converters
{
	/// <summary>
	/// Конвертер инверсии логического значения.
	/// </summary>
	public class InverseBooleanConverter : IValueConverter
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
			if (value is bool boolValue)
			{
				return !boolValue;
			}

			return false;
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
			if (value is bool boolValue)
			{
				return !boolValue;
			}

			return false;
		}
	}
}
