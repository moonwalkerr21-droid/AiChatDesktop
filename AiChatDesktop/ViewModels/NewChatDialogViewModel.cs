using AiChatDesktop.Models;
using AiChatDesktop.Models.Enums;
using AiChatDesktop.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AiChatDesktop.ViewModels;

/// <summary>
/// ViewModel диалога создания нового чата (выбор модели).
/// </summary>
public partial class NewChatDialogViewModel : ObservableObject
{
    public IReadOnlyList<ProviderType> AvailableProviders
    {
        get;
    } = new[]
    {
        ProviderType.OpenAiCompatible,
        ProviderType.Anthropic
    };

    [ObservableProperty]
    private ProviderType _selectedProvider;

    [ObservableProperty]
    private IReadOnlyList<ModelInfo> _availableModels = new List<ModelInfo>();

    [ObservableProperty]
    private ModelInfo? _selectedModel;

    [ObservableProperty]
    private string _selectedModelId = string.Empty;

    public event EventHandler<bool>? DialogResultRequested;

    public NewChatDialogViewModel()
    {
        _selectedProvider = ProviderType.OpenAiCompatible;
        UpdateAvailableModels();
        _selectedModel = AvailableModels.FirstOrDefault();
        _selectedModelId = _selectedModel?.Id ?? string.Empty;
    }

    private void UpdateAvailableModels()
    {
        AvailableModels = ModelCatalog.GetForProvider(SelectedProvider);
    }

    partial void OnSelectedProviderChanged(ProviderType value)
    {
        UpdateAvailableModels();

        if (!AvailableModels.Any(m => m.Id == SelectedModelId))
        {
            SelectedModel = AvailableModels.FirstOrDefault();
            SelectedModelId = SelectedModel?.Id ?? string.Empty;
        }
    }

    partial void OnSelectedModelChanged(ModelInfo? value)
    {
        if (value != null)
        {
            SelectedModelId = value.Id;
        }
    }

    partial void OnSelectedModelIdChanged(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            SelectedModel = null;
            return;
        }

        var match = AvailableModels.FirstOrDefault(m => m.Id == value);
        if (match != null && SelectedModel != match)
        {
            SelectedModel = match;
        }
    }

    [RelayCommand]
    private void Ok()
    {
        if (string.IsNullOrWhiteSpace(SelectedModelId))
        {
            return;
        }
        DialogResultRequested?.Invoke(this, true);
    }

    [RelayCommand]
    private void Cancel()
    {
        DialogResultRequested?.Invoke(this, false);
    }
}
