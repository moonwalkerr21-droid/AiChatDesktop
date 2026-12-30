using System.Text;
using System.Text.RegularExpressions;
using AiChatDesktop.Core.Enums;
using CommunityToolkit.Mvvm.ComponentModel;
using LiteDB;

namespace AiChatDesktop.Core.Models
{
	/// <summary>
	/// Представляет сообщение чата.
	/// </summary>
	public class Message : ObservableObject
	{
		#region Data
		#region Fields
		private static readonly Regex _fence = new(
			@"```(\w+)?[ \t]*\r?\n([\s\S]*?)(```|\z)",
			RegexOptions.Compiled | RegexOptions.CultureInvariant);

		private string _text = string.Empty;

		private StringBuilder? _stream;

		private string? _snapshot;

		private string _reasoning = string.Empty;

		private string _draft = string.Empty;

		private bool _editing;

		private bool _expanded;

		private bool _started;

		private MessageRole _role;

		private List<MessagePart>? _parts;

		private bool _canOpenCode;
		#endregion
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
		/// Дата создания сообщения.
		/// </summary>
		public DateTime CreatedAt
		{
			get;
			set;
		} = DateTime.UtcNow;

		/// <summary>
		/// Вложения сообщения.
		/// </summary>
		public List<Attachment> Attachments
		{
			get;
			set;
		} = new();

		/// <summary>
		/// Роль отправителя.
		/// </summary>
		public MessageRole Role
		{
			get => _role;
			set
			{
				if (SetProperty(ref _role, value))
				{
					InvalidateParts();
				}
			}
		}

		/// <summary>
		/// Текст сообщения.
		/// </summary>
		public string Text
		{
			get => _stream == null
				? _text
				: (_snapshot ??= _stream.ToString());

			set
			{
				value ??= string.Empty;

				if (_stream == null && value == _text)
				{
					return;
				}

				_text = value;

				_stream?.Clear().Append(value);

				_snapshot = null;

				InvalidateParts();

				OnPropertyChanged();
			}
		}

		/// <summary>
		/// Текст размышлений модели.
		/// </summary>
		public string ReasoningText
		{
			get => _reasoning;
			set
			{
				var had = HasReasoning;

				if (SetProperty(ref _reasoning, value ?? string.Empty)
					&& had != HasReasoning)
				{
					IsReasoningExpanded = IsThinking;

					OnPropertyChanged(nameof(HasReasoning));

					OnPropertyChanged(nameof(IsThinking));
				}
			}
		}

		/// <summary>
		/// Признак редактирования сообщения.
		/// </summary>
		[BsonIgnore]
		public bool IsEditing
		{
			get => _editing;
			set => SetProperty(ref _editing, value);
		}

		/// <summary>
		/// Черновик редактируемого сообщения.
		/// </summary>
		[BsonIgnore]
		public string EditDraft
		{
			get => _draft;
			set => SetProperty(
				ref _draft,
				value ?? string.Empty);
		}

		/// <summary>
		/// Признак раскрытого блока размышлений.
		/// </summary>
		[BsonIgnore]
		public bool IsReasoningExpanded
		{
			get => _expanded;
			set => SetProperty(ref _expanded, value);
		}

		/// <summary>
		/// Признак потоковой генерации.
		/// </summary>
		[BsonIgnore]
		public bool IsStreaming => _stream != null;

		/// <summary>
		/// Признак наличия размышлений.
		/// </summary>
		[BsonIgnore]
		public bool HasReasoning =>
			!string.IsNullOrWhiteSpace(_reasoning);

		/// <summary>
		/// Модель передаёт размышления и ещё не начала выводить ответ.
		/// </summary>
		[BsonIgnore]
		public bool IsThinking =>
			HasReasoning && IsStreaming && !_started;

		/// <summary>
		/// Разобранные части сообщения.
		/// </summary>
		[BsonIgnore]
		public IReadOnlyList<MessagePart> Parts =>
			IsStreaming
			? []
			: (_parts ??= ParseParts());

		/// <summary>
		/// Возможность открытия первого большого блока кода
		/// в боковой панели.
		/// </summary>
		[BsonIgnore]
		public bool CanOpenCode
		{
			get
			{
				if (IsStreaming || Role != MessageRole.Assistant)
				{
					return false;
				}

				_ = Parts;

				return _canOpenCode;
			}
		}
		#endregion

		#region Public
		/// <summary>
		/// Переводит сообщение в режим потоковой генерации.
		/// </summary>
		internal void BeginStreaming()
		{
			if (IsStreaming)
			{
				return;
			}

			_started = !string.IsNullOrWhiteSpace(_text);

			_stream = new StringBuilder(_text);

			_snapshot = null;

			OnPropertyChanged(nameof(IsStreaming));

			OnPropertyChanged(nameof(IsThinking));

			InvalidateParts();
		}

		/// <summary>
		/// Добавляет очередной фрагмент ответа.
		/// </summary>
		internal void AppendStreamingText(string text)
		{
			if (_stream == null || string.IsNullOrEmpty(text))
			{
				return;
			}

			if (!_started && !string.IsNullOrWhiteSpace(text))
			{
				_started = true;

				IsReasoningExpanded = false;

				OnPropertyChanged(nameof(IsThinking));
			}

			_stream.Append(text);

			_snapshot = null;

			OnPropertyChanged(nameof(Text));
		}

		/// <summary>
		/// Завершает потоковую генерацию.
		/// </summary>
		internal void CompleteStreaming()
		{
			if (_stream == null)
			{
				return;
			}

			if (!_started)
			{
				IsReasoningExpanded = false;
			}

			_text = Text;

			_stream = null;

			_snapshot = null;

			OnPropertyChanged(nameof(IsStreaming));

			OnPropertyChanged(nameof(IsThinking));

			OnPropertyChanged(nameof(Parts));

			OnPropertyChanged(nameof(CanOpenCode));
		}
		#endregion

		#region Private
		/// <summary>
		/// Сбрасывает кэш разобранных частей сообщения.
		/// </summary>
		private void InvalidateParts()
		{
			_parts = null;

			OnPropertyChanged(nameof(Parts));

			OnPropertyChanged(nameof(CanOpenCode));
		}

		/// <summary>
		/// Разбирает сообщение на текстовые и кодовые части.
		/// </summary>
		private List<MessagePart> ParseParts()
		{
			var result = new List<MessagePart>();

			var user = Role == MessageRole.User;

			var start = 0;

			var firstCode = true;

			_canOpenCode = false;

			void AddText(int end)
			{
				if (end > start)
				{
					result.Add(new MessagePart
						{
							Content = _text[start..end],
							IsUser = user
						});
				}
			}

			if (_text.Contains("```", StringComparison.Ordinal))
			{
				foreach (Match match in _fence.Matches(_text))
				{
					AddText(match.Index);

					var code = match.Groups[2].Value;

					if (firstCode)
					{
						_canOpenCode =
							match.Groups[3].Length == 3
							&& code.AsSpan().Count('\n') >= 19;

						firstCode = false;
					}

					result.Add(new MessagePart
						{
							IsCode = true,
							IsUser = user,

							Language = match.Groups[1].Success
								? match.Groups[1].Value
								: "text",

							Content = code
						});

					start = match.Index + match.Length;
				}
			}

			AddText(_text.Length);

			return result;
		}
		#endregion
	}
}
