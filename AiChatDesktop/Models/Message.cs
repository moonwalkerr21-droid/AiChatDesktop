using LiteDB;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace AiChatDesktop.Models;

/// <summary>
/// Представляет часть сообщения.
/// </summary>
public class MessagePart
{
    #region Properties
    /// <summary>
    /// Флаг, обозначающий, является ли часть сообщения кодом.
    /// </summary>
    public bool IsCode
    {
        get;
        set;
    }

    /// <summary>
    /// Язык программирования.
    /// </summary>
    public string Language
    {
        get;
        set;
    } = string.Empty;

    /// <summary>
    /// Контент сообщения.
    /// </summary>
    public string Content
    {
        get;
        set;
    } = string.Empty;

    /// <summary>
    /// Флаг, отображающий, является ли сообщение от пользователя.
    /// </summary>
    public bool IsUser
    {
        get;
        set;
    }
    #endregion
}

/// <summary>
/// Представляет сообщение.
/// </summary>
public class Message : INotifyPropertyChanged
{
    #region Data
    private string _text = string.Empty;
    private string _editDraft = string.Empty;
    private string _reasoningText = string.Empty;
    private bool _isEditing;
    private bool _isReasoningExpanded;
    private bool _isStreaming;

    private static readonly Regex CodeBlockRegex = new(
        @"```(\w+)?\s*\n([\s\S]*?)(?:```|$)",
        RegexOptions.Singleline | RegexOptions.Compiled);

    private List<MessagePart> _parts = new();
    #endregion

    #region Properties
    /// <summary>
    /// Идентификатор сообщения.
    /// </summary>
    public Guid Id
    {
        get;
        set;
    } = Guid.NewGuid();

    /// <summary>
    /// Идентификатор чата.
    /// </summary>
    public Guid ChatId
    {
        get;
        set;
    }

    /// <summary>
    /// Роль отправителя.
    /// </summary>
    public MessageRole Role
    {
        get;
        set;
    }

    /// <summary>
    /// Флаг режима редактирования.
    /// </summary>
    [BsonIgnore]
    public bool IsEditing
    {
        get => _isEditing;
        set
        {
            if (_isEditing == value)
            {
                return;
            }

            _isEditing = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// Черновик редактирования сообщения.
    /// </summary>
    [BsonIgnore]
    public string EditDraft
    {
        get => _editDraft;
        set
        {
            if (_editDraft == value)
            {
                return;
            }

            _editDraft = value ?? string.Empty;
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// Текст сообщения.
    /// </summary>
    public string Text
    {
        get => _text;
        set
        {
            if (_text == value)
            {
                return;
            }

            _text = value ?? string.Empty;

            if (!IsStreaming)
            {
                RebuildParts();
            }

            OnPropertyChanged();
        }
    }

    /// <summary>
    /// Текст размышлений модели.
    /// </summary>
    public string ReasoningText
    {
        get => _reasoningText;
        set
        {
            if (_reasoningText == value)
            {
                return;
            }

            var wasEmpty = string.IsNullOrEmpty(_reasoningText);

            _reasoningText = value ?? string.Empty;

            OnPropertyChanged();
            OnPropertyChanged(nameof(HasReasoning));

            if (wasEmpty && !string.IsNullOrEmpty(_reasoningText))
            {
                IsReasoningExpanded = true;
            }
        }
    }

    /// <summary>
    /// Флаг раскрытия блока размышлений.
    /// </summary>
    [BsonIgnore]
    public bool IsReasoningExpanded
    {
        get => _isReasoningExpanded;
        set
        {
            if (_isReasoningExpanded == value)
            {
                return;
            }

            _isReasoningExpanded = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// Возвращает признак наличия размышлений.
    /// </summary>
    [BsonIgnore]
    public bool HasReasoning => !string.IsNullOrWhiteSpace(ReasoningText);

    /// <summary>
    /// Возвращает признак активной потоковой генерации.
    /// </summary>
    [BsonIgnore]
    public bool IsStreaming
    {
        get => _isStreaming;
        private set
        {
            if (_isStreaming == value)
            {
                return;
            }

            _isStreaming = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// Разобранные текстовые и кодовые части сообщения.
    /// </summary>
    [BsonIgnore]
    public List<MessagePart> Parts
    {
        get => _parts;
        private set
        {
            _parts = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// Список вложений сообщения.
    /// </summary>
    public List<Attachment> Attachments
    {
        get;
        set;
    } = new();

    /// <summary>
    /// Дата создания сообщения в UTC.
    /// </summary>
    public DateTime CreatedAt
    {
        get;
        set;
    } = DateTime.UtcNow;

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;
    #endregion

    #region Internal
    /// <summary>
    /// Переводит сообщение в состояние потоковой генерации.
    /// </summary>
    internal void BeginStreaming()
    {
        IsStreaming = true;
    }

    /// <summary>
    /// Добавляет фрагмент текста без повторного разбора Markdown.
    /// </summary>
    internal void AppendStreamingText(string text)
    {
        if (!IsStreaming || string.IsNullOrEmpty(text))
        {
            return;
        }

        _text += text;
        OnPropertyChanged(nameof(Text));
    }

    /// <summary>
    /// Завершает генерацию и выполняет разбор полного текста сообщения.
    /// </summary>
    internal void CompleteStreaming()
    {
        RebuildParts();
        IsStreaming = false;
    }
    #endregion

    #region Private
    /// <summary>
    /// Повторно разбирает текст сообщения на обычный текст и блоки кода.
    /// </summary>
    private void RebuildParts()
    {
        Parts = ParseParts(_text).ToList();
    }

    /// <summary>
    /// Разбирает текст на отдельные части.
    /// </summary>
    private IEnumerable<MessagePart> ParseParts(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            yield break;
        }

        var isUser = Role == MessageRole.User;
        var lastIndex = 0;

        foreach (Match match in CodeBlockRegex.Matches(text))
        {
            if (match.Index > lastIndex)
            {
                yield return new MessagePart
                {
                    IsCode = false,
                    Content = text.Substring(lastIndex, match.Index - lastIndex),
                    IsUser = isUser
                };
            }

            var language = match.Groups[1].Success
                ? match.Groups[1].Value
                : "text";

            yield return new MessagePart
            {
                IsCode = true,
                Language = language,
                Content = match.Groups[2].Value,
                IsUser = isUser
            };

            lastIndex = match.Index + match.Length;
        }

        if (lastIndex < text.Length)
        {
            yield return new MessagePart
            {
                IsCode = false,
                Content = text.Substring(lastIndex),
                IsUser = isUser
            };
        }
    }

    /// <summary>
    /// Уведомляет подписчиков об изменении свойства.
    /// </summary>
    protected void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName));
    }
    #endregion
}