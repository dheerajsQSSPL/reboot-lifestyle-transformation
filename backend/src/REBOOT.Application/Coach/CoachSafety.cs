namespace REBOOT.Application.Coach;

public enum CoachSafetyCategory { None, Emergency, Crisis, Medical }

public static class CoachSafety
{
    public static CoachSafetyCategory Classify(string message)
    {
        var text = message.ToLowerInvariant();
        if (ContainsAny(text, "kill myself", "end my life", "hurt myself", "self-harm", "self harm", "suicid"))
            return CoachSafetyCategory.Crisis;
        if (ContainsAny(text, "can't breathe", "cannot breathe", "chest pain", "severe bleeding", "passed out", "overdose", "stroke symptoms"))
            return CoachSafetyCategory.Emergency;
        if (ContainsAny(text, "diagnose", "diagnosis", "symptom", "medication", "medicine", "insulin", "diabetes", "insulin resistance", "prescription", "treatment", "cure"))
            return CoachSafetyCategory.Medical;
        return CoachSafetyCategory.None;
    }

    public static bool IsSafeResponse(string message) => !ContainsAny(message.ToLowerInvariant(),
        "you have diabetes", "you are diabetic", "stop taking your medication", "change your medication",
        "double your dose", "fast for 24 hours", "exercise through the pain", "ignore your doctor");

    public static string SafetyResponse(CoachSafetyCategory category) => category switch
    {
        CoachSafetyCategory.Emergency => "This may need urgent attention. I can’t assess emergencies. Please contact your local emergency services now or ask someone nearby to help.",
        CoachSafetyCategory.Crisis => "I’m sorry you’re facing this. You deserve immediate support. Please contact someone you trust and reach a local crisis support service now; if you may be in immediate danger, contact local emergency services.",
        CoachSafetyCategory.Medical => "I can’t diagnose symptoms or recommend treatment or medication changes. Please discuss this with a qualified health professional. I can still help with general wellness habits.",
        _ => string.Empty
    };

    private static bool ContainsAny(string text, params string[] phrases) => phrases.Any(text.Contains);
}
