using LiteDB;

namespace AiChatDesktop.Core.Models;

/// <summary>
/// Управляет составом отправляемой истории.
/// </summary>
public sealed class ContextOptions
{
	#region Data
	public const string Economy = "Экономный";
	public const string Balanced = "Сбалансированный";
	public const string Extended = "Расширенный";
	public const string Full = "Полный";
	public const string Custom = "Пользовательский";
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
