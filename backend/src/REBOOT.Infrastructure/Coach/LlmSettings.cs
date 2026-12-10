namespace REBOOT.Infrastructure.Coach;

public sealed class LlmSettings
{
    public const string SectionName = "Llm";
    public string Provider { get; set; } = "";
    public string Model { get; set; } = "";
    public string ApiKey { get; set; } = "";

    public bool IsConfigured => string.Equals(Provider, OpenAiResponsesProvider.Provider, StringComparison.OrdinalIgnoreCase) &&
        !string.IsNullOrWhiteSpace(Model) && !Model.StartsWith("REPLACE_", StringComparison.OrdinalIgnoreCase) &&
        !string.IsNullOrWhiteSpace(ApiKey) && !ApiKey.StartsWith("REPLACE_", StringComparison.OrdinalIgnoreCase);
}
