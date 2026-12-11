using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace AiChatDesktop.Converters;

/// <summary>
/// Конвертер, возвращающий <see cref="Visibility.Visible"/>, если значение не null,
/// </summary>
public class NullToVisibilityConverter : IValueConverter
{
    /// <summary>
    /// Проверяет значение на null и возвращает соответствующую видимость.
    /// </summary>
    /// <param name="value">Проверяемое значение.</param>
    /// <returns>Visible при не-null, иначе Collapsed.</returns>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not null)
        {
            return Visibility.Visible;
        }

        return Visibility.Collapsed;
    }

    /// <summary>
    /// Обратное преобразование не поддерживается.
    /// </summary>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
