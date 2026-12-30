using AiChatDesktop.Core.Enums;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace AiChatDesktop.Core.Models;

/// <summary>
/// Модель чата.
/// </summary>
public class Chat : INotifyPropertyChanged
{
	#region Data
	private string _title = "Новый чат";
	private bool _isEditingTitle;
	#endregion

	#region Properties
	/// <summary>
	/// Идентификатор чата.
	/// </summary>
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
	[LiteDB.BsonIgnore]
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
	} = string.Empty;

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

	[LiteDB.BsonIgnore]
	public List<Message> Messages
	{
		get;
		set;
	} = new();

	/// <summary>
	/// Параметры контекста текущего чата.
	/// </summary>
	public ContextOptions Context
	{
		get;
		set;
	} = new();

	/// <summary>
	/// Идентификатор подключения чата.
	/// </summary>
	public Guid ProfileId
	{
		get;
		set;
	}

	/// <summary>
	/// Фактический расход входных токенов.
	/// </summary>
	public long? LastInputTokens
	{
		get;
		set;
	}

	/// <summary>
	/// Фактический расход выходных токенов.
	/// </summary>
	public long? LastOutputTokens
	{
		get;
		set;
	}
	#endregion

	#region Events
	public event PropertyChangedEventHandler? PropertyChanged;
	#endregion

	#region Protected
	protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
	}
	#endregion
}
