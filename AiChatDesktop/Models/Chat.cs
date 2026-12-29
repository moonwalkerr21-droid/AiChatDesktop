using AiChatDesktop.Models.Enums;
using CommunityToolkit.Mvvm.ComponentModel;
using LiteDB;

namespace AiChatDesktop.Models;

public class Chat : ObservableObject
{
    private string _title = "Новый чат";
    private bool _isEditingTitle;

    public Guid Id { get; set; } = Guid.NewGuid();

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    [BsonIgnore]
    public bool IsEditingTitle
    {
        get => _isEditingTitle;
        set => SetProperty(ref _isEditingTitle, value);
    }

    public ProviderType Provider { get; set; } = ProviderType.OpenAiCompatible;
    public string ModelId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public List<Message> Messages { get; set; } = new();

    public ContextOptions Context { get; set; } = new();
    public long? LastInputTokens { get; set; }
    public long? LastOutputTokens { get; set; }
}
