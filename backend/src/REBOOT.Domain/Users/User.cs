namespace REBOOT.Domain.Users;

public sealed class User
{
    private User() { }

    public User(string fullName, string email, string passwordHash, DateTimeOffset createdAt)
    {
        Id = Guid.NewGuid();
        FullName = fullName;
        Email = NormalizeEmail(email);
        PasswordHash = passwordHash;
        CreatedAt = createdAt;
        IsActive = true;
    }

    public Guid Id { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public bool IsActive { get; private set; }
    public bool LifestyleCoachConsentGranted { get; private set; }
    public DateTimeOffset? LifestyleCoachConsentUpdatedAt { get; private set; }
    public string? LifestyleCoachConsentPolicyVersion { get; private set; }

    public void SetLifestyleCoachConsent(bool isGranted, DateTimeOffset updatedAt, string policyVersion)
    {
        if (string.IsNullOrWhiteSpace(policyVersion) || policyVersion.Length > 32)
            throw new ArgumentException("A consent policy version is required.", nameof(policyVersion));

        LifestyleCoachConsentGranted = isGranted;
        LifestyleCoachConsentUpdatedAt = updatedAt;
        LifestyleCoachConsentPolicyVersion = policyVersion;
    }

    public static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();
}
