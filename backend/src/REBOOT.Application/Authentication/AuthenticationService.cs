using System.ComponentModel.DataAnnotations;
using REBOOT.Domain.Users;

namespace REBOOT.Application.Authentication;

public sealed class AuthenticationService(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    ITokenIssuer tokenIssuer)
{
    public async Task<AuthenticationResult?> RegisterAsync(
        string fullName,
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Trim().Length > 100 ||
            !new EmailAddressAttribute().IsValid(email) || email.Trim().Length > 254 ||
            password.Length < 12 || password.Length > 128)
        {
            return null;
        }

        var normalizedEmail = User.NormalizeEmail(email);
        if (await users.FindByEmailAsync(normalizedEmail, cancellationToken) is not null)
        {
            return null;
        }

        var user = new User(fullName.Trim(), normalizedEmail, string.Empty, DateTimeOffset.UtcNow);
        user = new User(user.FullName, user.Email, passwordHasher.Hash(user, password), user.CreatedAt);
        if (!await users.TryAddAsync(user, cancellationToken))
        {
            return null;
        }

        return new AuthenticationResult(ToAuthenticatedUser(user), tokenIssuer.Issue(user));
    }

    public async Task<AuthenticationResult?> LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Trim().Length > 254 ||
            string.IsNullOrEmpty(password) || password.Length > 128)
        {
            return null;
        }

        var user = await users.FindByEmailAsync(User.NormalizeEmail(email), cancellationToken);
        if (user is null || !user.IsActive ||
            !passwordHasher.Verify(user, user.PasswordHash, password))
        {
            return null;
        }

        return new AuthenticationResult(ToAuthenticatedUser(user), tokenIssuer.Issue(user));
    }

    public async Task<AuthenticatedUser?> GetCurrentUserAsync(Guid id, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(id, cancellationToken);
        return user is { IsActive: true } ? ToAuthenticatedUser(user) : null;
    }

    private static AuthenticatedUser ToAuthenticatedUser(User user) =>
        new(user.Id, user.FullName, user.Email);
}
