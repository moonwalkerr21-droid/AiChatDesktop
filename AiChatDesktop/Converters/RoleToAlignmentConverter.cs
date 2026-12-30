using AiChatDesktop.Core.Enums;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace AiChatDesktop.Converters;

/// <summary>
/// Конвертер роли отправителя в горизонтальное выравнивание элемента.
/// </summary>
public class RoleToAlignmentConverter : IValueConverter
{
    /// <summary>
    /// Преобразует <see cref="MessageRole"/> в <see cref="HorizontalAlignment"/>.
    /// </summary>
    /// <param name="value">Роль отправителя.</param>
    /// <returns>Выравнивание: Right для пользователя, Stretch для ассистента.</returns>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is MessageRole role && role == MessageRole.User)
        {
            return HorizontalAlignment.Right;
        }

        return HorizontalAlignment.Stretch;
    }

    /// <summary>
    /// Обратное преобразование не поддерживается.
    /// </summary>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
