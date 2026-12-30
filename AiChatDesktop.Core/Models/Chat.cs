using System.ComponentModel;
using System.Runtime.CompilerServices;
using AiChatDesktop.Core.Enums;

namespace AiChatDesktop.Core.Models
{
	/// <summary>
	/// Модель чата.
	/// </summary>
	public class Chat : INotifyPropertyChanged
	{
		#region Data
		#region Fields
		private string _title = "Новый чат";

		private bool _isEditingTitle;
		#endregion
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

		/// <summary>
		/// Возвращает или задаёт заголовок чата.
		/// </summary>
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

		/// <summary>
		/// Возвращает или задаёт провайдера модели.
		/// </summary>
		public ProviderType Provider
		{
			get;
			set;
		} = ProviderType.OpenAiCompatible;

		/// <summary>
		/// Возвращает или задаёт идентификатор модели.
		/// </summary>
		public string ModelId
		{
			get;
			set;
		} = string.Empty;

		/// <summary>
		/// Возвращает или задаёт время создания чата в UTC.
		/// </summary>
		public DateTime CreatedAt
		{
			get;
			set;
		} = DateTime.UtcNow;

		/// <summary>
		/// Возвращает или задаёт время последнего изменения чата в UTC.
		/// </summary>
		public DateTime UpdatedAt
		{
			get;
			set;
		} = DateTime.UtcNow;

		/// <summary>
		/// Возвращает или задаёт сообщения текущего чата.
		/// </summary>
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

		/// <inheritdoc />
		public event PropertyChangedEventHandler? PropertyChanged;
		#endregion

		#region Public
		/// <summary>
		/// Уведомляет подписчиков об изменении свойства.
		/// </summary>
		/// <param name="propertyName">Имя изменённого свойства.</param>
		protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
		{
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
		}
		#endregion
	}
}
