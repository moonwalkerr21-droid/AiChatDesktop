using System.Collections.ObjectModel;
using AiChatDesktop.Models;
using AiChatDesktop.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AiChatDesktop.ViewModels;

/// <summary>
/// ViewModel поля ввода.
/// </summary>
public partial class PromptInputViewModel : ObservableObject
{
	private readonly IModelCapabilitiesService _modelCapabilities;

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
	public ObservableCollection<Attachment> Attachments
	{
		get;
	} = new();

	/// <summary>
	/// Событие запроса отправки.
	/// </summary>
	public event EventHandler? SendRequested;

	/// <summary>
	/// Событие запроса отмены.
	/// </summary>
	public event EventHandler? CancelRequested;

	/// <summary>
	/// Создаёт ViewModel с сервисом определения возможностей моделей.
	/// </summary>
	public PromptInputViewModel(IModelCapabilitiesService modelCapabilities)
	{
		_modelCapabilities = modelCapabilities;
	}

	/// <summary>
	/// Устанавливает модель текущего чата и обновляет поддержку веб-поиска.
	/// </summary>
	/// <param name="modelId">Идентификатор модели.</param>
	public void SetCurrentModel(string? modelId)
	{
		if (string.IsNullOrWhiteSpace(modelId))
		{
			CurrentModelDisplay = "Модель не задана";
			IsWebSearchSupported = false;
			IsWebSearchEnabled = false;
			return;
		}

		CurrentModelDisplay = modelId;
		IsWebSearchSupported = _modelCapabilities.SupportsWebSearch(modelId);

		if (!IsWebSearchSupported)
		{
			IsWebSearchEnabled = false;
		}
	}

	/// <summary>
	/// Возвращает снимок коллекции вложений.
	/// </summary>
	public IReadOnlyList<Attachment> GetAttachments() => Attachments.ToList();

	/// <summary>
	/// Очищает поле ввода и вложения.
	/// </summary>
	public void ClearInput()
	{
		PromptText = string.Empty;
		Attachments.Clear();
	}

	/// <summary>
	/// Устанавливает признак активной генерации.
	/// </summary>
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

	[RelayCommand]
	private void Cancel() => CancelRequested?.Invoke(this, EventArgs.Empty);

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