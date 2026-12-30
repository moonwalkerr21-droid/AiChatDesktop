using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace AiChatDesktop.Converters
{
	/// <summary>
	/// Конвертер, возвращающий <see cref="Visibility.Visible" />, если значение не null,
	/// </summary>
	public class NullToVisibilityConverter : IValueConverter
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
			if (value is not null)
			{
				return Visibility.Visible;
			}

			return Visibility.Collapsed;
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
