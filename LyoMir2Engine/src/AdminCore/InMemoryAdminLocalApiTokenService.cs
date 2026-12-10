using System.Collections.Concurrent;
using System.Security.Cryptography;
using AdminContracts;

namespace AdminCore;

public sealed class InMemoryAdminLocalApiTokenService : IAdminLocalApiTokenService
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromMinutes(10);

    private readonly ConcurrentDictionary<string, TokenEntry> tokens = new(StringComparer.Ordinal);

    public ValueTask<AdminLocalApiTokenDto> IssueAsync(string actor, IReadOnlyList<string> scopes, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        CleanupExpiredTokens();

        var normalizedScopes = (scopes ?? Array.Empty<string>())
            .Where(scope => !string.IsNullOrWhiteSpace(scope))
            .Select(scope => scope.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(scope => scope, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (normalizedScopes.Length == 0)
        {
            throw new ArgumentException("至少需要一个本机管理作用域。", nameof(scopes));
        }

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var expiresAtUtc = DateTimeOffset.UtcNow.Add(TokenLifetime);
        tokens[token] = new TokenEntry
        {
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor.Trim(),
            ExpiresAtUtc = expiresAtUtc,
            Scopes = normalizedScopes
        };

        return ValueTask.FromResult(new AdminLocalApiTokenDto
        {
            AccessToken = token,
            ExpiresAtUtc = expiresAtUtc,
            Scopes = normalizedScopes
        });
    }

    public ValueTask<bool> ValidateAsync(string accessToken, string requiredScope, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        CleanupExpiredTokens();

        if (!tokens.TryGetValue(accessToken ?? string.Empty, out var token))
        {
            return ValueTask.FromResult(false);
        }

        if (token.ExpiresAtUtc < DateTimeOffset.UtcNow)
        {
            tokens.TryRemove(accessToken ?? string.Empty, out _);
            return ValueTask.FromResult(false);
        }

        var isValid = token.Scopes.Contains(requiredScope, StringComparer.OrdinalIgnoreCase);
        return ValueTask.FromResult(isValid);
    }

    private void CleanupExpiredTokens()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var item in tokens)
        {
            if (item.Value.ExpiresAtUtc < now)
            {
                tokens.TryRemove(item.Key, out _);
            }
        }
    }

    private sealed class TokenEntry
    {
        public string Actor { get; init; } = string.Empty;

        public DateTimeOffset ExpiresAtUtc { get; init; }

        public IReadOnlyList<string> Scopes { get; init; } = Array.Empty<string>();
    }
}
