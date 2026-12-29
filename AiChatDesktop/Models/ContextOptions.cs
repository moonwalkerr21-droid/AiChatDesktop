using LiteDB;

namespace AiChatDesktop.Models;

public sealed class ContextOptions
{
    public const string Economy = "Экономный";
    public const string Balanced = "Сбалансированный";
    public const string Extended = "Расширенный";
    public const string Full = "Полный";
    public const string Custom = "Пользовательский";

    public string Mode { get; set; } = Balanced;
    public int Budget { get; set; } = 32768;
    public int Turns { get; set; } = 12;
    public bool Summarize { get; set; } = true;
    public List<Guid> Pins { get; set; } = new();
    public Guid? CompactThrough { get; set; }

    [BsonIgnore]
    public int Limit => Mode switch
    {
        Economy => 4096,
        Balanced => 12288,
        Extended => 32768,
        _ => Math.Clamp(Budget, 1024, 2000000)
    };
}
