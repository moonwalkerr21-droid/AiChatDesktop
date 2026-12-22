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
}

/// <summary>
/// Представляет сообщение.
/// </summary>
public class Message : INotifyPropertyChanged
{
	private string _text = string.Empty;
	private string _editDraft = string.Empty;
	private string _reasoningText = string.Empty;
	private bool _isEditing;
	private bool _isReasoningExpanded;

	private static readonly Regex CodeBlockRegex = new(
		@"```(\w+)?\s*\n([\s\S]*?)(?:```|$)",
		RegexOptions.Singleline | RegexOptions.Compiled);

	private List<MessagePart> _parts = new();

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
	/// Флаг режима редактирования — состояние интерфейса, не сохраняется в БД.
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
	/// Черновик редактирования. Исходный Text меняется только после подтверждения.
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
			Parts = ParseParts(_text).ToList();
			OnPropertyChanged();
		}
	}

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

	public bool HasReasoning => !string.IsNullOrWhiteSpace(ReasoningText);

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

			var language = match.Groups[1].Success ? match.Groups[1].Value : "text";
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

	protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
	}
}
