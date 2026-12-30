using AiChatDesktop.Models;
using AiChatDesktop.Models.Enums;
using AiChatDesktop.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using System.Text;

namespace AiChatDesktop.ViewModels;

/// <summary>
/// ViewModel поля ввода сообщения.
/// </summary>
public partial class PromptInputViewModel : ObservableObject
{
	#region Data
	private readonly IModelCapabilitiesService _capabilities;
	private readonly ISettingsService _settings;
	private readonly IChatStorageService _storage;

	[ObservableProperty]
	private string _profileName = string.Empty;

	[ObservableProperty]
	private Chat? _currentChat;

	private readonly ConditionalWeakTable<
		Chat,
		ObservableCollection<Attachment>> _drafts = new();

	[ObservableProperty]
	private ObservableCollection<Attachment> _attachments = new();

	[ObservableProperty]
	private string _promptText = string.Empty;

	[ObservableProperty]
	private string _currentModelDisplay = "Модель не задана";

	[ObservableProperty]
	private bool _isGenerating;

	[ObservableProperty]
	private string? _validationError;

	[ObservableProperty]
	private bool _isWebSearchSupported;

	[ObservableProperty]
	private bool _isWebSearchEnabled;
	#endregion

	#region Properties
	/// <summary>
	/// Инструкция профиля, закреплённого за выбранным чатом.
	/// </summary>
	public string SystemPrompt => CurrentChat == null
		? string.Empty
		: _settings.LoadProfile(CurrentChat.ProfileId).SystemPrompt;
	#endregion

	#region Events
	/// <summary>
	/// Очищает редактор после подтверждения записи сообщения.
	/// </summary>
	public event EventHandler? InputCleared;

	public event EventHandler? SendRequested;

	public event EventHandler? CancelRequested;
	#endregion

	#region .ctor
	/// <summary>
	/// Инициализирует ViewModel поля ввода.
	/// </summary>
	public PromptInputViewModel(
		IModelCapabilitiesService capabilities,
		ISettingsService settings,
		SidebarViewModel sidebar,
		IChatStorageService storage)
	{
		_capabilities = capabilities;
		_settings = settings;
		_storage = storage;

		sidebar.ChatSelected += OnChatSelected;

		OnChatSelected(
			sidebar,
			sidebar.SelectedChat);
	}
	#endregion

	#region Public
	/// <summary>
	/// Сохраняет параметры текущего чата без перезаписи переписки.
	/// </summary>
	public async Task SaveContextAsync(Chat chat, ContextOptions options)
	{
		if (chat != CurrentChat || IsGenerating)
		{
			throw new InvalidOperationException("Сейчас нельзя изменить параметры чата.");
		}

		var previous = chat.Context;
		chat.Context = options;

		try
		{
			await Task.Run(() => _storage.SaveHeader(chat));
		}
		catch
		{
			chat.Context = previous;
			throw;
		}
	}

	/// <summary>
	/// Устанавливает текущую модель.
	/// </summary>
	public void SetCurrentModel(string? modelId)
	{
		var config = _settings.Load();

		var provider = config.ApiSource == ApiSourceType.CustomApi
			? config.CustomApiFormat
			: _capabilities.IsAnthropicModel(modelId)
				? ProviderType.Anthropic
				: ProviderType.OpenAiCompatible;

		SetCurrentModel(
			modelId,
			provider,
			config.ApiSource);
	}

	/// <summary>
	/// Устанавливает модель и определяет доступные возможности.
	/// </summary>
	public void SetCurrentModel(
		string? modelId,
		ProviderType provider,
		ApiSourceType apiSource)
	{
		CurrentModelDisplay = string.IsNullOrWhiteSpace(modelId)
			? "Модель не задана"
			: modelId;

		IsWebSearchSupported = _capabilities.SupportsWebSearch(
			modelId,
			provider,
			apiSource);

		if (!IsWebSearchSupported)
		{
			IsWebSearchEnabled = false;
		}
	}

	/// <summary>
	/// Проверяет поддержку изображений выбранной моделью.
	/// </summary>
	public void CheckVision(Chat chat)
	{
		var config = _settings.LoadProfile(chat.ProfileId);

		if (config.ApiSource == ApiSourceType.CustomApi
			&& config.CustomApiFormat != chat.Provider)
		{
			throw new InvalidOperationException(
				"Формат своего API не совпадает с форматом чата.");
		}

		if (!_capabilities.SupportsVision(
				chat.ModelId,
				chat.Provider,
				config.ApiSource))
		{
			throw new InvalidOperationException(
				$"Для модели «{chat.ModelId}» не настроен Vision.");
		}
	}

	/// <summary>
	/// Возвращает список прикреплённых файлов.
	/// </summary>
	public IReadOnlyList<Attachment> GetAttachments()
	{
		return Attachments.ToList();
	}

	/// <summary>
	/// Проверяет ограничения и добавляет вложение.
	/// </summary>
	public bool TryAddAttachment(Attachment? attachment)
	{
		if (attachment == null)
		{
			return false;
		}

		static long Size(Attachment item)
		{
			return item.SizeBytes > 0
				? item.SizeBytes
				: Encoding.UTF8.GetByteCount(
					item.Content ?? string.Empty);
		}

		ValidationError = Attachments.Count >= 10
			? "Можно прикрепить не более 10 файлов."
			: Size(attachment) > 5L * 1024 * 1024
				? "Размер одного вложения превышает 5 МБ."
				: Attachments.Sum(Size) + Size(attachment)
				  > 20L * 1024 * 1024
					? "Общий размер вложений превышает 20 МБ."
					: null;

		if (ValidationError != null)
		{
			return false;
		}

		Attachments.Add(attachment);

		return true;
	}

	/// <summary>
	/// Очищает поле ввода и прикреплённые файлы.
	/// </summary>
	public void ClearInput()
	{
		PromptText = string.Empty;

		Attachments.Clear();
		InputCleared?.Invoke(this, EventArgs.Empty);

		ValidationError = null;
	}

	/// <summary>
	/// Устанавливает состояние генерации ответа.
	/// </summary>
	public void SetGenerating(bool value)
	{
		IsGenerating = value;
	}
	#endregion

	#region Commands
	[RelayCommand]
	private void Send()
	{
		if (IsGenerating)
		{
			return;
		}

		if (string.IsNullOrWhiteSpace(PromptText)
			&& Attachments.Count == 0)
		{
			ValidationError =
				"Введите текст запроса или прикрепите файл.";

			return;
		}

		ValidationError = null;

		SendRequested?.Invoke(this, EventArgs.Empty);
	}

	[RelayCommand]
	private void Cancel()
	{
		CancelRequested?.Invoke(this, EventArgs.Empty);
	}

	[RelayCommand]
	private void RemoveAttachment(Attachment? attachment)
	{
		if (attachment != null
			&& Attachments.Remove(attachment))
		{
			ValidationError = null;
		}
	}
	#endregion

	#region Private
	/// <summary>
	/// Переключает коллекцию вложений при выборе другого чата.
	/// </summary>
	private void OnChatSelected(
		object? sender,
		Chat? chat)
	{
		CurrentChat = chat;
		Attachments = chat == null
			? new()
			: _drafts.GetOrCreateValue(chat);

		ValidationError = null;
	}
	#endregion
}
