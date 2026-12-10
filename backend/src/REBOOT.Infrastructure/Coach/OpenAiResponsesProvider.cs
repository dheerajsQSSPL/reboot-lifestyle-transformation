using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using REBOOT.Application.Coach;

namespace REBOOT.Infrastructure.Coach;

public sealed class OpenAiResponsesProvider(HttpClient httpClient, IOptions<LlmSettings> settings) : ICoachProvider
{
    public const string Provider = "OpenAI";
    private static readonly Uri ResponsesUri = new("https://api.openai.com/v1/responses");
    private readonly LlmSettings _settings = settings.Value;

    public string ProviderName => Provider;
    public bool IsConfigured => _settings.IsConfigured;

    public async Task<CoachProviderResult> GenerateAsync(string instructions, string input, CancellationToken cancellationToken)
    {
        if (!IsConfigured) return CoachProviderResult.Failure("not_configured");

        using var request = new HttpRequestMessage(HttpMethod.Post, ResponsesUri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.ApiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Content = new StringContent(JsonSerializer.Serialize(new
        {
            model = _settings.Model,
            instructions,
            input,
            max_output_tokens = 600
        }), Encoding.UTF8, "application/json");

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
                return CoachProviderResult.Failure(response.StatusCode switch
                {
                    HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => "provider_authentication",
                    HttpStatusCode.TooManyRequests => "provider_rate_limited",
                    _ => "provider_unavailable"
                });
            if (response.Content.Headers.ContentLength is > 65_536)
                return CoachProviderResult.Failure("provider_response_too_large");

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            if (document.RootElement.ValueKind != JsonValueKind.Object ||
                !document.RootElement.TryGetProperty("output", out var output) || output.ValueKind != JsonValueKind.Array)
                return CoachProviderResult.Failure("provider_response_malformed");

            foreach (var item in output.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object ||
                    !item.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array)
                    return CoachProviderResult.Failure("provider_response_malformed");
                foreach (var part in content.EnumerateArray())
                {
                    if (part.ValueKind != JsonValueKind.Object)
                        return CoachProviderResult.Failure("provider_response_malformed");
                    if (part.TryGetProperty("type", out var type) && type.ValueKind == JsonValueKind.String && type.GetString() == "output_text")
                    {
                        if (!part.TryGetProperty("text", out var text) || text.ValueKind != JsonValueKind.String)
                            return CoachProviderResult.Failure("provider_response_malformed");
                        var value = text.GetString()?.Trim();
                        return string.IsNullOrWhiteSpace(value)
                            ? CoachProviderResult.Failure("provider_response_empty")
                            : CoachProviderResult.Success(value);
                    }
                }
            }
            return CoachProviderResult.Failure("provider_response_empty");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return CoachProviderResult.Failure("provider_timeout");
        }
        catch (HttpRequestException)
        {
            return CoachProviderResult.Failure("provider_unavailable");
        }
        catch (JsonException)
        {
            return CoachProviderResult.Failure("provider_response_malformed");
        }
        catch (IOException)
        {
            return CoachProviderResult.Failure("provider_unavailable");
        }
    }
}
