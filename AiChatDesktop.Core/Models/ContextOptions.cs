using LiteDB;

namespace AiChatDesktop.Core.Models
{
	/// <summary>
	/// Управляет составом отправляемой истории.
	/// </summary>
	public sealed class ContextOptions
	{
		#region Data
		#region Consts
		/// <summary>
		/// Ограничивает историю четырьмя последними парами и закреплениями.
		/// </summary>
		public const string Economy = "Экономный";

		/// <summary>
		/// Задаёт стандартный бюджет с автоцитатами.
		/// </summary>
		public const string Balanced = "Сбалансированный";

		/// <summary>
		/// Увеличивает бюджет для объёмных запросов.
		/// </summary>
		public const string Extended = "Расширенный";

		/// <summary>
		/// Включает всю доступную историю.
		/// </summary>
		public const string Full = "Полный";

		/// <summary>
		/// Использует заданные пользователем ограничения.
		/// </summary>
		public const string Custom = "Пользовательский";
		#endregion
		#endregion

		#region Properties
		/// <summary>
		/// Режим формирования запроса.
		/// </summary>
		public string Mode
		{
			get;
			set;
		} = Balanced;

		/// <summary>
		/// Пользовательский бюджет входных токенов.
		/// </summary>
		public int Budget
		{
			get;
			set;
		} = 32768;

		/// <summary>
		/// Количество последних пар сообщений.
		/// </summary>
		public int Turns
		{
			get;
			set;
		} = 12;

		/// <summary>
		/// Добавлять цитаты из предыдущей переписки.
		/// </summary>
		public bool Summarize
		{
			get;
			set;
		} = true;

		/// <summary>
		/// Идентификаторы закреплённых сообщений.
		/// </summary>
		public List<Guid> Pins
		{
			get;
			set;
		} = new();

		/// <summary>
		/// Последняя пара, включённая в ручное сжатие.
		/// </summary>
		public Guid? CompactThrough
		{
			get;
			set;
		}

		/// <summary>
		/// Возвращает бюджет входных токенов для выбранного режима.
		/// </summary>
		[BsonIgnore]
		public int Limit => Mode switch
		{
			Economy => 4096,
			Balanced => 12288,
			Extended => 32768,
			_ => Math.Clamp(Budget, 1024, 2000000)
		};
		#endregion
	}
}
