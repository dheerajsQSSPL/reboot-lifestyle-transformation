using REBOOT.Domain.Users;

namespace REBOOT.Application.Authentication;

public sealed record AuthenticatedUser(Guid Id, string FullName, string Email);
public sealed record TokenResult(string Value, DateTime ExpiresAtUtc);
public sealed record AuthenticationResult(AuthenticatedUser User, TokenResult Token);

public interface IUserRepository
{
    Task<User?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);
    Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> TryAddAsync(User user, CancellationToken cancellationToken);
}

public interface IPasswordHasher
{
    string Hash(User user, string password);
    bool Verify(User user, string passwordHash, string password);
}

public interface ITokenIssuer
{
    TokenResult Issue(User user);
}
