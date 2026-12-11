using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace AiChatDesktop.Models;

/// <summary>
/// Часть сообщения.
/// </summary>
public class MessagePart
{
    public bool IsCode
    {
        get;
        set;
    }

    public string Language
    {
        get;
        set;
    } = string.Empty;

    public string Content
    {
        get;
        set;
    } = string.Empty;

    /// <summary>
    /// Отправлено ли это сообщение пользователем (для выравнивания).
    /// </summary>
    public bool IsUser
    {
        get;
        set;
    }
}

/// <summary>
/// Модель сообщения в чате.
/// </summary>
public class Message : INotifyPropertyChanged
{
    private string _text = string.Empty;
    private static readonly Regex CodeBlockRegex = new(@"```(\w+)?\s*\n([\s\S]*?)(?:```|$)", RegexOptions.Singleline | RegexOptions.Compiled);
    private List<MessagePart> _parts = new();
    private bool _isEditing;

    public Guid Id
    {
        get;
        set;
    } = Guid.NewGuid();

    public Guid ChatId
    {
        get;
        set;
    }

    public MessageRole Role
    {
        get;
        set;
    }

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
    /// Текстовое содержимое сообщения.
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
            _text = value;
            Parts = ParseParts(_text).ToList();
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// Разбитый на блоки текст..
    /// </summary>
    public List<MessagePart> Parts
    {
        get => _parts;
        private set
        {
            _parts = value;
            OnPropertyChanged();
        }
    }

    public List<Attachment> Attachments
    {
        get;
        set;
    } = new();

    public DateTime CreatedAt
    {
        get;
        set;
    } = DateTime.UtcNow;

    public event PropertyChangedEventHandler? PropertyChanged;

    private IEnumerable<MessagePart> ParseParts(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            yield break;
        }

        bool isUser = Role == MessageRole.User;
        int lastIndex = 0;

        foreach (Match match in CodeBlockRegex.Matches(text))
        {
            if (match.Index > lastIndex)
            {
                yield return new MessagePart { IsCode = false, Content = text.Substring(lastIndex, match.Index - lastIndex), IsUser = isUser };
            }

            var language = match.Groups[1].Success ? match.Groups[1].Value : "text";
            yield return new MessagePart { IsCode = true, Language = language, Content = match.Groups[2].Value, IsUser = isUser };

            lastIndex = match.Index + match.Length;
        }

        if (lastIndex < text.Length)
        {
            yield return new MessagePart { IsCode = false, Content = text.Substring(lastIndex), IsUser = isUser };
        }
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}