namespace Assistant.Application.Assistant;

public sealed class AssistantSettings
{
    public const string SectionName = "Assistant";

    public string BaseUrl { get; set; } = "https://opencode.ai/inference/go/openai/v1";
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "muse-spark-1.3-contributor";
    public int MaxTokens { get; set; } = 16000;
    public int MaxToolIterations { get; set; } = 3;
}
