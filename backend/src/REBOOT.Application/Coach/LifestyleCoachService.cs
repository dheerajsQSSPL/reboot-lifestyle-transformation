using REBOOT.Application.Analytics;
using REBOOT.Domain.Users;

namespace REBOOT.Application.Coach;

public sealed class LifestyleCoachService(
    ICoachConsentRepository consentRepository,
    ICoachContextPreparer contextPreparer,
    ICoachProvider provider,
    TimeProvider timeProvider)
{
    public const string ConsentPolicyVersion = "v1";

    public async Task<CoachStatusResponse> GetStatusAsync(Guid userId, CancellationToken cancellationToken)
    {
        var consent = await consentRepository.GetAsync(userId, cancellationToken);
        return new CoachStatusResponse(provider.ProviderName, provider.IsConfigured,
            consent?.IsGranted ?? false, consent?.UpdatedAt, consent?.PolicyVersion);
    }

    public async Task<CoachConsentResponse?> GetConsentAsync(Guid userId, CancellationToken cancellationToken)
    {
        var consent = await consentRepository.GetAsync(userId, cancellationToken);
        return consent is null ? null : new CoachConsentResponse(consent.IsGranted, consent.UpdatedAt, consent.PolicyVersion);
    }

    public async Task<CoachConsentResponse?> SetConsentAsync(Guid userId, bool isGranted, CancellationToken cancellationToken)
    {
        var consent = await consentRepository.SetAsync(userId, isGranted, timeProvider.GetUtcNow(), ConsentPolicyVersion, cancellationToken);
        return consent is null ? null : new CoachConsentResponse(consent.IsGranted, consent.UpdatedAt, consent.PolicyVersion);
    }

    public async Task<CoachReplyResponse> ChatAsync(Guid userId, string message, CancellationToken cancellationToken)
    {
        var category = CoachSafety.Classify(message);
        if (category != CoachSafetyCategory.None)
            return new CoachReplyResponse(CoachSafety.SafetyResponse(category), "safety", null, false);

        var consent = await consentRepository.GetAsync(userId, cancellationToken);
        if (consent?.IsGranted != true)
            return new CoachReplyResponse(GeneralFallback(message), "deterministic", null, false);

        var scope = GetScope(message);
        var context = await contextPreparer.PrepareAsync(userId, "7d", scope, cancellationToken);
        return await GenerateOrFallbackAsync(userId, "7d", context, message, cancellationToken);
    }

    public async Task<CoachReplyResponse> GetDailySuggestionsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var consent = await consentRepository.GetAsync(userId, cancellationToken);
        if (consent?.IsGranted != true)
            return new CoachReplyResponse(FormatSuggestions(DeterministicSuggestions(null)), "deterministic", "7d", false);

        var context = await contextPreparer.PrepareAsync(userId, "7d", CoachContextScope.DailySuggestions, cancellationToken);
        const string request = "Give exactly three small, optional lifestyle suggestions for today. Use the supplied assessment, challenge, and recent-record summary only where relevant. Do not infer missing data.";
        return await GenerateOrFallbackAsync(userId, "7d", context, request, cancellationToken);
    }

    public async Task<CoachReplyResponse?> GetProgressSummaryAsync(
        Guid userId, string period, CancellationToken cancellationToken)
    {
        if (period is not ("7d" or "30d")) return null;
        var consent = await consentRepository.GetAsync(userId, cancellationToken);
        if (consent?.IsGranted != true)
        {
            var label = period == "7d" ? "last seven days" : "last thirty days";
            return new CoachReplyResponse($"I can summarize your {label} after you enable personalized context sharing. No personal records were shared. For now, choose one small routine you would like to make easier.", "deterministic", period, false);
        }

        var context = await contextPreparer.PrepareAsync(userId, period, CoachContextScope.DailySuggestions, cancellationToken);
        var request = $"Explain the user's recorded progress for the {period} period. Identify only supported patterns, include dates and recorded-day counts, note missing records, and offer no more than two practical next steps.";
        return await GenerateOrFallbackAsync(userId, period, context, request, cancellationToken);
    }

    private async Task<CoachReplyResponse> GenerateOrFallbackAsync(
        Guid userId, string period, CoachContext context, string userMessage, CancellationToken cancellationToken)
    {
        var latestConsent = await consentRepository.GetAsync(userId, cancellationToken);
        if (latestConsent?.IsGranted == true && provider.IsConfigured)
        {
            var input = CoachPromptBuilder.BuildInput(userMessage, context);
            var result = await provider.GenerateAsync(CoachPromptBuilder.Instructions, input, cancellationToken);
            var content = result.Message?.Trim();
            if (result.IsSuccess && !string.IsNullOrWhiteSpace(content) && content.Length <= 4000 && CoachSafety.IsSafeResponse(content))
                return new CoachReplyResponse(content, "ai", context.DateRangeUtc, true);
            return new CoachReplyResponse(FormatSuggestions(DeterministicSuggestions(context)), "deterministic", context.DateRangeUtc, true);
        }

        return new CoachReplyResponse(FormatSuggestions(DeterministicSuggestions(context)), "deterministic", context.DateRangeUtc, false);
    }

    private static CoachContextScope GetScope(string message)
    {
        var text = message.ToLowerInvariant();
        var scope = CoachContextScope.None;
        if (ContainsAny(text, "progress", "summarize", "summary", "last seven", "last 7", "last thirty", "last 30", "recorded less", "what should i focus"))
            return CoachContextScope.DailySuggestions;
        if (ContainsAny(text, "sleep", "bedtime", "wind-down", "wind down")) scope |= CoachContextScope.Sleep;
        if (ContainsAny(text, "activity", "exercise", "movement", "workout", "walking")) scope |= CoachContextScope.Activity;
        if (ContainsAny(text, "nutrition", "meal", "food", "fruit", "vegetable", "water", "hydration")) scope |= CoachContextScope.Nutrition;
        if (ContainsAny(text, "screen", "phone", "device", "digital")) scope |= CoachContextScope.DigitalWellbeing;
        if (ContainsAny(text, "habit", "consistent", "routine", "relax", "stress")) scope |= CoachContextScope.Habits;
        if (ContainsAny(text, "task", "challenge", "phase", "day ")) scope |= CoachContextScope.Challenge;
        return scope;
    }

    private static IReadOnlyList<string> DeterministicSuggestions(CoachContext? context)
    {
        var suggestions = new List<string>();
        if (context?.Challenge is { TodayTasks.Count: > 0 } challenge)
            suggestions.Add($"Consider choosing one of today's challenge tasks: {challenge.TodayTasks[0]}.");
        if (context?.Progress is { SleepRecordedDays: not null } progress)
            suggestions.Add($"You recorded sleep on {progress.SleepRecordedDays} of {progress.RangeDays} days in the supplied period. If a steadier wind-down is a goal, choose one small cue to repeat tonight.");
        if (context?.Progress is { CompletedHabitEntries: not null, HabitEntries: > 0 } habits)
            suggestions.Add($"You completed {habits.CompletedHabitEntries} of {habits.HabitEntries} recorded habit entries. Pick one habit you want to make easier to repeat.");
        if (suggestions.Count == 0)
            suggestions.Add("Choose one small routine that fits your day, such as setting out what you need for tomorrow.");
        suggestions.Add("Keep the step comfortable and adjust it to your needs; this is general wellness guidance, not medical advice.");
        return suggestions.Take(3).ToArray();
    }

    private static string FormatSuggestions(IReadOnlyList<string> suggestions) => string.Join(Environment.NewLine, suggestions.Select((item, index) => $"{index + 1}. {item}"));

    private static string GeneralFallback(string message)
    {
        var text = message.ToLowerInvariant();
        if (ContainsAny(text, "sleep", "bedtime", "wind-down", "wind down"))
            return "Personalized sharing is off, so I haven’t sent your records or message to an AI provider. A general idea: choose one calming, repeatable cue before bed, such as dimming lights or putting tomorrow’s essentials in place. Adjust it to what works for you.";
        if (ContainsAny(text, "screen", "phone", "device"))
            return "Personalized sharing is off, so I haven’t sent your records or message to an AI provider. A general idea: pick one short screen-free moment, such as during a meal, and decide in advance where the device will go.";
        if (ContainsAny(text, "activity", "exercise", "movement", "walk"))
            return "Personalized sharing is off, so I haven’t sent your records or message to an AI provider. A general idea: choose a comfortable movement break that fits your current routine, and stop if you feel pain or unwell.";
        if (ContainsAny(text, "habit", "consistent", "routine"))
            return "Personalized sharing is off, so I haven’t sent your records or message to an AI provider. A general idea: attach one small habit to a routine you already do and keep the first step easy to repeat.";
        return "Personalized sharing is off, so I haven’t sent your records or message to an AI provider. I can offer general wellness ideas: start with one small, comfortable action and adjust it to your needs.";
    }

    private static bool ContainsAny(string text, params string[] phrases) => phrases.Any(text.Contains);
}
