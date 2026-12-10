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

    public static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();
}
