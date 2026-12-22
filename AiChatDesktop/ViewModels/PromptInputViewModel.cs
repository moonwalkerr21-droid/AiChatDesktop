using System.Collections.ObjectModel;
using System.Text;
using AiChatDesktop.Models;
using AiChatDesktop.Models.Enums;
using AiChatDesktop.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AiChatDesktop.ViewModels;

/// <summary>
/// ViewModel поля ввода.
/// </summary>
public partial class PromptInputViewModel : ObservableObject
{
	private const int MaxAttachmentCount = 10;
	private const long MaxSingleAttachmentSizeBytes = 5L * 1024 * 1024;
	private const long MaxTotalAttachmentSizeBytes = 20L * 1024 * 1024;

	private readonly IModelCapabilitiesService _modelCapabilities;
	private readonly ISettingsService _settingsService;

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

	/// <summary>
	/// Коллекция прикреплённых файлов.
	/// </summary>
	public ObservableCollection<Attachment> Attachments { get; } = new();

	public event EventHandler? SendRequested;
	public event EventHandler? CancelRequested;

	public PromptInputViewModel(
		IModelCapabilitiesService modelCapabilities,
		ISettingsService settingsService)
	{
		_modelCapabilities = modelCapabilities;
		_settingsService = settingsService;
	}

	/// <summary>
	/// Совместимый вызов для мест, где провайдер не передаётся явно.
	/// Основной сценарий использует перегрузку с provider и apiSource.
	/// </summary>
	public void SetCurrentModel(string? modelId)
	{
		var settings = _settingsService.Load();
		var provider = settings.ApiSource == ApiSourceType.CustomApi
			? settings.CustomApiFormat
			: (_modelCapabilities.IsAnthropicModel(modelId)
				? ProviderType.Anthropic
				: ProviderType.OpenAiCompatible);

		SetCurrentModel(modelId, provider, settings.ApiSource);
	}

	/// <summary>
	/// Устанавливает модель текущего чата и определяет поддержку веб-поиска
	/// для фактической пары провайдер/источник API.
	/// </summary>
	public void SetCurrentModel(string? modelId, ProviderType provider, ApiSourceType apiSource)
	{
		if (string.IsNullOrWhiteSpace(modelId))
		{
			CurrentModelDisplay = "Модель не задана";
			IsWebSearchSupported = false;
			IsWebSearchEnabled = false;
			return;
		}

		CurrentModelDisplay = modelId;
		IsWebSearchSupported = _modelCapabilities.SupportsWebSearch(modelId, provider, apiSource);

		if (!IsWebSearchSupported)
		{
			IsWebSearchEnabled = false;
		}
	}

	public IReadOnlyList<Attachment> GetAttachments() => Attachments.ToList();

	/// <summary>
	/// Проверяет ограничения коллекции и добавляет файл.
	/// Дополнительная проверка находится во ViewModel, чтобы ограничение
	/// соблюдалось не только при загрузке через WPF-контрол.
	/// </summary>
	public bool TryAddAttachment(Attachment? attachment)
	{
		if (attachment is null)
		{
			return false;
		}

		if (Attachments.Count >= MaxAttachmentCount)
		{
			ValidationError = $"Можно прикрепить не более {MaxAttachmentCount} файлов к одному сообщению.";
			return false;
		}

		var attachmentSize = GetAttachmentSize(attachment);
		if (attachmentSize > MaxSingleAttachmentSizeBytes)
		{
			ValidationError = "Размер одного вложения не должен превышать 5 МБ.";
			return false;
		}

		var currentTotalSize = Attachments.Sum(GetAttachmentSize);
		if (currentTotalSize + attachmentSize > MaxTotalAttachmentSizeBytes)
		{
			ValidationError = "Общий размер вложений не должен превышать 20 МБ.";
			return false;
		}

		Attachments.Add(attachment);
		ValidationError = null;
		return true;
	}

	/// <summary>
	/// Позволяет code-behind показать пользователю причину, по которой файл
	/// невозможно прикрепить или прочитать.
	/// </summary>
	public void ReportAttachmentError(string message)
	{
		ValidationError = message;
	}

	private static long GetAttachmentSize(Attachment attachment)
	{
		if (attachment.SizeBytes > 0)
		{
			return attachment.SizeBytes;
		}

		return Encoding.UTF8.GetByteCount(attachment.Content ?? string.Empty);
	}

	public void ClearInput()
	{
		PromptText = string.Empty;
		Attachments.Clear();
		ValidationError = null;
	}

	public void SetGenerating(bool value) => IsGenerating = value;

	[RelayCommand]
	private void Send()
	{
		if (IsGenerating)
		{
			return;
		}

		if (string.IsNullOrWhiteSpace(PromptText) && Attachments.Count == 0)
		{
			ValidationError = "Введите текст запроса или прикрепите файл.";
			return;
		}

		ValidationError = null;
		SendRequested?.Invoke(this, EventArgs.Empty);
	}

	[RelayCommand]
	private void Cancel() => CancelRequested?.Invoke(this, EventArgs.Empty);

	[RelayCommand]
	private void AttachFile(Attachment? attachment)
	{
		TryAddAttachment(attachment);
	}

	[RelayCommand]
	private void RemoveAttachment(Attachment? attachment)
	{
		if (attachment is not null && Attachments.Remove(attachment))
		{
			ValidationError = null;
		}
	}
}