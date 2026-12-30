using AiChatDesktop.Core.Interfaces;
using AiChatDesktop.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.IO;
using System.Windows;

namespace AiChatDesktop.ViewModels;

/// <summary>
/// ViewModel правой панели с кодом.
/// </summary>
public partial class CodePanelViewModel : ObservableObject
{
    private const string SaveFileFilter = "Текстовый файл (*.txt)|*.txt|Все файлы (*.*)|*.*";
    private const string DefaultFileName = "code.txt";

    private readonly IFileDialogService _fileDialog;

    [ObservableProperty]
    private string _codeText = string.Empty;

    [ObservableProperty]
    private string _language = "C#";

    [ObservableProperty]
    private string _title = "Код";

    [ObservableProperty]
    private bool _isVisible;

    [ObservableProperty]
    private string? _errorMessage;

    /// <summary>
    /// Инициализирует экземпляр типа <see cref="CodePanelViewModel"/>.
    /// </summary>
    public CodePanelViewModel(IFileDialogService fileDialog)
    {
        _fileDialog = fileDialog;
    }

    /// <summary>
    /// Показывает панель с переданным кодом.
    /// </summary>
    public void Show(string code, string language = "C#", string title = "Код")
    {
        CodeText = code ?? string.Empty;
        Language = language;
        Title = title;
        ErrorMessage = null;
        IsVisible = true;
    }

    /// <summary>
    /// Скрывает панель.
    /// </summary>
    public void Hide() => IsVisible = false;

    [RelayCommand]
    private void Copy()
    {
        if (string.IsNullOrEmpty(CodeText))
        {
            return;
        }

        try
        {
            Clipboard.SetText(CodeText);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private void SaveAs()
    {
        var path = _fileDialog.SaveFile(SaveFileFilter, "Сохранить код", DefaultFileName);
        if (path is null)
        {
            return;
        }

        try
        {
            File.WriteAllText(path, CodeText);
            ErrorMessage = null;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private void Close() => Hide();
}
