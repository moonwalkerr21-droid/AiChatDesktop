using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using System.Text;
using AiChatDesktop.Core.Enums;
using AiChatDesktop.Core.Interfaces;
using AiChatDesktop.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AiChatDesktop.ViewModels
{
	/// <summary>
	/// ViewModel поля ввода сообщения.
	/// </summary>
	public partial class PromptInputViewModel : ObservableObject
	{
		#region Data
		#region Fields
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

		[ObservableProperty]
		private string _attachmentHint = "Добавить файл";

		[ObservableProperty]
		private string _searchHint = "Поиск в интернете";
		#endregion
		#endregion

		#region Properties
		/// <summary>
		/// Инструкция профиля, закреплённого за выбранным чатом.
		/// </summary>
		public string SystemPrompt => CurrentChat == null
			? string.Empty
			: _settings.LoadProfile(CurrentChat.ProfileId).SystemPrompt;

		/// <summary>
		/// Очищает редактор после подтверждения записи сообщения.
		/// </summary>
		public event EventHandler? InputCleared;

		/// <summary>
		/// Возникает при запросе отправки сообщения.
		/// </summary>
		public event EventHandler? SendRequested;

		/// <summary>
		/// Возникает при запросе остановки генерации.
		/// </summary>
		public event EventHandler? CancelRequested;
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует ViewModel поля ввода.
		/// </summary>
		/// <param name="capabilities">Сервис проверки возможностей моделей.</param>
		/// <param name="settings">Сервис настроек.</param>
		/// <param name="sidebar">Модель боковой панели.</param>
		/// <param name="storage">Хранилище чатов.</param>
		public PromptInputViewModel(
			IModelCapabilitiesService capabilities,
			ISettingsService settings,
			SidebarViewModel sidebar,
			IChatStorageService storage
		)
		{
			_capabilities = capabilities
				?? throw new ArgumentNullException(nameof(capabilities));
			_settings = settings
				?? throw new ArgumentNullException(nameof(settings));
			_storage = storage
				?? throw new ArgumentNullException(nameof(storage));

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
		/// <param name="chat">Чат для выполнения операции.</param>
		/// <param name="options">Настройки контекста.</param>
		public async Task SaveContextAsync(
			Chat chat,
			ContextOptions options
		)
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
		/// <param name="modelId">Идентификатор модели.</param>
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
				config);
		}

		/// <summary>
		/// Устанавливает модель и определяет доступные возможности.
		/// </summary>
		/// <param name="modelId">Идентификатор модели.</param>
		/// <param name="provider">Формат API провайдера.</param>
		/// <param name="apiSource">Источник API.</param>
		public void SetCurrentModel(
			string? modelId,
			ProviderType provider,
			ApiSourceType apiSource
		)
		{
			SetCurrentModel(modelId, provider, new AppSettings
			{
				ApiSource = apiSource,
				CustomApiFormat = provider
			});
		}

		/// <summary>
		/// Обновляет подсказки и доступ к поиску после смены профиля.
		/// </summary>
		/// <param name="modelId">Идентификатор модели.</param>
		/// <param name="provider">Формат сообщений.</param>
		/// <param name="settings">Настройки выбранного профиля.</param>
		public void SetCurrentModel(
			string? modelId,
			ProviderType provider,
			AppSettings settings
		)
		{
			CurrentModelDisplay = string.IsNullOrWhiteSpace(modelId)
				? "Модель не задана"
				: modelId;

			var access = _capabilities.Resolve(modelId, provider, settings);

			AttachmentHint = access.IsVisionTrial
				? "PNG и JPEG в пробном режиме. Модель может отклонить изображение."
				: access.CanSendImages
					? "Добавить текст, PNG или JPEG"
					: "Добавить текст. Пробную отправку изображений можно разрешить в настройках профиля.";

			SearchHint = access.IsSearchTrial
				? "Пробный поиск. Сервер может отклонить запрос или взимать дополнительную плату."
				: "Разрешить поиск в интернете. Модель решает, нужен ли поиск. Возможна дополнительная плата.";

			IsWebSearchSupported = access.CanSearch;

			if (!IsWebSearchSupported)
			{
				IsWebSearchEnabled = false;
			}
		}

		/// <summary>
		/// Проверяет поддержку изображений выбранной моделью.
		/// </summary>
		/// <param name="chat">Чат для выполнения операции.</param>
		public void CheckVision(Chat chat)
		{
			var config = _settings.LoadProfile(chat.ProfileId);

			if (config.ApiSource == ApiSourceType.CustomApi
				&& config.CustomApiFormat != chat.Provider)
			{
				throw new InvalidOperationException(
					"Формат своего API не совпадает с форматом чата.");
			}

			if (!_capabilities.Resolve(chat.ModelId, chat.Provider, config).CanSendImages)
			{
				throw new InvalidOperationException(
					$"Для «{chat.ModelId}» включите пробную отправку изображений "
					+ $"в настройках профиля «{config.ProfileName}».");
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
		/// <param name="attachment">Добавляемое вложение.</param>
		/// <returns>Признак успешного выполнения операции.</returns>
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
		/// <param name="value">Признак выполняющейся генерации.</param>
		public void SetGenerating(bool value)
		{
			IsGenerating = value;
		}
		#endregion

		#region Private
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

		/// <summary>
		/// Переключает коллекцию вложений при выборе другого чата.
		/// </summary>
		private void OnChatSelected(
			object? sender,
			Chat? chat
		)
		{
			if (CurrentChat?.Id != chat?.Id)
			{
				IsWebSearchEnabled = false;
			}

			CurrentChat = chat;
			Attachments = chat == null
				? new()
				: _drafts.GetOrCreateValue(chat);

			ValidationError = null;
		}
		#endregion
	}
}
