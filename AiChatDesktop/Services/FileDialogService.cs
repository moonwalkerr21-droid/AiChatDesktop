using AiChatDesktop.Services.Interfaces;
using Microsoft.Win32;

namespace AiChatDesktop.Services;

/// <summary>
/// Реализация <see cref="IFileDialogService"/>.
/// </summary>
public class FileDialogService : IFileDialogService
{
    /// <inheritdoc />
    public string? OpenFile(string filter, string title)
    {
        var dialog = new OpenFileDialog { Filter = filter, Title = title };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    /// <inheritdoc />
    public string? SaveFile(string filter, string title, string defaultFileName)
    {
        var dialog = new SaveFileDialog
        {
            Filter = filter,
            Title = title,
            FileName = defaultFileName
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
