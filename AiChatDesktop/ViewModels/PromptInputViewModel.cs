using AiChatDesktop.Models;
using AiChatDesktop.Models.Enums;
using AiChatDesktop.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace AiChatDesktop.ViewModels;

/// <summary>
/// ViewModel поля ввода.
/// </summary>
public partial class PromptInputViewModel : ObservableObject
{
    [ObservableProperty] private string _promptText = string.Empty;
    [ObservableProperty] private string _currentModelDisplay = "Модель не задана";
    [ObservableProperty] private bool _isGenerating;
    [ObservableProperty] private string? _validationError;

    public ObservableCollection<Attachment> Attachments 
    { 
        get; 
    } = new();

    public event EventHandler? SendRequested;
    public event EventHandler? CancelRequested;

    public void SetCurrentModel(string? modelId)
    {
        if (string.IsNullOrWhiteSpace(modelId))
        {
            CurrentModelDisplay = "Модель не задана";
            return;
        }
        var display = ModelCatalog.GetDisplayName(modelId);
        CurrentModelDisplay = display == modelId ? modelId : $"{display} ({modelId})";
    }

    public IReadOnlyList<Attachment> GetAttachments() => Attachments.ToList();

    public void ClearInput()
    {
        PromptText = string.Empty;
        Attachments.Clear();
    }

    public void SetGenerating(bool value) => IsGenerating = value;

    [RelayCommand]
    private void Send()
    {
        if (IsGenerating)
        { 
            return; 
        }
        if (string.IsNullOrWhiteSpace(PromptText))
        {
            ValidationError = "Введите текст запроса.";
            return;
        }
        ValidationError = null;
        SendRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand] private void Cancel() => CancelRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void AttachFile(Attachment? attachment)
    {
        if (attachment != null) 
        { 
            Attachments.Add(attachment); 
        }
    }

    [RelayCommand]
    private void RemoveAttachment(Attachment? attachment)
    {
        if (attachment != null) 
        { 
            Attachments.Remove(attachment); 
        }
    }
}
