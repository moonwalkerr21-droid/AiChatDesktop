using AiChatDesktop.Models.Dto.Anthropic;
using System.Text.Json.Serialization;

namespace AiChatDesktop.Models.Dto;

/// <summary>
/// Тело запроса к Anthropic Messages API.
/// </summary>
public class AnthropicRequest
{
    [JsonPropertyName("model")]
    public string Model
    {
        get;
        set;
    } = string.Empty;

    [JsonPropertyName("max_tokens")]
    public int MaxTokens
    {
        get;
        set;
    } = 8192;

    [JsonPropertyName("system")]
    public string? System
    {
        get;
        set;
    }

    [JsonPropertyName("messages")]
    public List<AnthropicMessage> Messages
    {
        get;
        set;
    } = new();

    [JsonPropertyName("stream")]
    public bool Stream
    {
        get;
        set;
    } = true;

    /// <summary>
    /// Настройки расширенного мышления.
    /// </summary>
    [JsonPropertyName("thinking")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AnthropicThinking? Thinking
    {
        get;
        set;
    }

    /// <summary>
    /// Настройки вывода (используется для адаптивного мышления в оригинальном API Anthropic).
    /// </summary>
    [JsonPropertyName("output_config")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AnthropicOutputConfig? OutputConfig
    {
        get;
        set;
    }

    /// <summary>
    /// Уровень усилий рассуждения (используется шлюзом ProxyAPI для универсальной настройки).
    /// </summary>
    [JsonPropertyName("reasoning_effort")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ReasoningEffort
    {
        get;
        set;
    }
}

public class AnthropicThinking
{
    [JsonPropertyName("type")]
    public string Type
    {
        get;
        set;
    } = "enabled";

    [JsonPropertyName("budget_tokens")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int BudgetTokens
    {
        get;
        set;
    } = 4096;
}

public class AnthropicOutputConfig
{
    [JsonPropertyName("effort")]
    public string Effort
    {
        get;
        set;
    } = "medium";
}