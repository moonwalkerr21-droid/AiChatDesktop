using AiChatDesktop.Models.Enums;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace AiChatDesktop.Models;

/// <summary>
/// Модель чата.
/// </summary>
public class Chat : INotifyPropertyChanged
{
    private string _title = "Новый чат";
    private bool _isEditingTitle;

    public Guid Id
    {
        get;
        set;
    } = Guid.NewGuid();

    public string Title
    {
        get => _title;
        set
        {
            if (_title == value)
            {
                return;
            }
            _title = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// Флаг, указывающий, что название чата сейчас редактируется.
    /// </summary>
    public bool IsEditingTitle
    {
        get => _isEditingTitle;
        set
        {
            if (_isEditingTitle == value)
            {
                return;
            }
            _isEditingTitle = value;
            OnPropertyChanged();
        }
    }

    public ProviderType Provider
    {
        get;
        set;
    } = ProviderType.OpenAiCompatible;

    public string ModelId
    {
        get;
        set;
    } = ApiConstants.DefaultOpenAiModel;

    public DateTime CreatedAt
    {
        get;
        set;
    } = DateTime.UtcNow;

    public DateTime UpdatedAt
    {
        get;
        set;
    } = DateTime.UtcNow;

    public List<Message> Messages
    {
        get;
        set;
    } = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
