using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace ATEQ.LeakTest.Web.Services;

public sealed class AuthService
{
    public const string CookieName = "ateq_operator_session";
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(8);
    private readonly ConcurrentDictionary<string, AuthSession> _sessions = new(StringComparer.Ordinal);

    public AuthSession CreateSession(string operatorId, string operatorName)
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
        var session = new AuthSession(token, operatorId, operatorName, DateTimeOffset.UtcNow.Add(SessionLifetime));
        _sessions[token] = session;
        return session;
    }

    public bool TryGetSession(HttpRequest request, out AuthSession session)
    {
        session = null!;
        if (!request.Cookies.TryGetValue(CookieName, out var token) || string.IsNullOrWhiteSpace(token)) return false;
        if (!_sessions.TryGetValue(token, out var found)) return false;
        session = found;
        if (session.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            _sessions.TryRemove(token, out _);
            session = null!;
            return false;
        }
        return true;
    }

    public void SetCookie(HttpResponse response, AuthSession session)
    {
        response.Cookies.Append(CookieName, session.Token, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = false,
            Expires = session.ExpiresAt
        });
    }

    public void SignOut(HttpRequest request, HttpResponse response)
    {
        if (request.Cookies.TryGetValue(CookieName, out var token))
            _sessions.TryRemove(token, out _);
        response.Cookies.Delete(CookieName);
    }
}

public sealed record AuthSession(string Token, string OperatorId, string OperatorName, DateTimeOffset ExpiresAt);
