using System.Globalization;
using System.Windows.Data;

namespace AiChatDesktop.Converters;

/// <summary>
/// Конвертер числового значения стоимости в строку с символом рубля.
/// </summary>
public class CostToRublesConverter : IValueConverter
{
    /// <summary>
    /// Форматирует decimal-значение стоимости в строку с рублями.
    /// </summary>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is decimal rubles)
        {
            return $"{rubles:F2} ₽";
        }

        return string.Empty;
    }

    /// <summary>
    /// Обратное преобразование не поддерживается.
    /// </summary>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
