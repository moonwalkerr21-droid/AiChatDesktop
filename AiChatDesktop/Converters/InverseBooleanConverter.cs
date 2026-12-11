using System.Globalization;
using System.Windows.Data;

namespace AiChatDesktop.Converters;

/// <summary>
/// Конвертер инверсии логического значения.
/// </summary>
public class InverseBooleanConverter : IValueConverter
{
    /// <summary>
    /// Инвертирует булево значение.
    /// </summary>
    /// <param name="value">Исходное значение.</param>
    /// <returns>Инвертированное булево значение.</returns>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool boolValue)
        {
            return !boolValue;
        }

        return false;
    }

    /// <summary>
    /// Обратное преобразование не поддерживается.
    /// </summary>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool boolValue)
        {
            return !boolValue;
        }

        return false;
    }
}
