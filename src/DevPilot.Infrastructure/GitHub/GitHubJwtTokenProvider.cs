using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace DevPilot.Infrastructure.GitHub;

public sealed class GitHubJwtTokenProvider(IConfiguration configuration, ILogger<GitHubJwtTokenProvider> logger)
{
    private string? _cachedToken;
    private DateTime _tokenExpiry = DateTime.MinValue;

    public async Task<string> GetInstallationTokenAsync(CancellationToken ct = default)
    {
        if (_cachedToken is not null && DateTime.UtcNow < _tokenExpiry.AddMinutes(-2))
            return _cachedToken;

        var jwt = CreateAppJwt();
        var installationId = configuration["GitHub:InstallationId"]
            ?? throw new InvalidOperationException("GitHub:InstallationId not configured.");

        using var client = new HttpClient();
        client.DefaultRequestHeaders.Add("User-Agent", "DevPilot/1.0");
        client.DefaultRequestHeaders.Add("Accept", "application/vnd.github+json");
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", jwt);

        var response = await client.PostAsync(
            $"https://api.github.com/app/installations/{installationId}/access_tokens",
            null, ct);

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync(ct);

        using var doc = JsonDocument.Parse(body);
        var token = doc.RootElement.GetProperty("token").GetString()
            ?? throw new InvalidOperationException("No token in GitHub response.");

        if (doc.RootElement.TryGetProperty("expires_at", out var expiresEl) &&
            DateTime.TryParse(expiresEl.GetString(), out var expiry))
        {
            _tokenExpiry = expiry.ToUniversalTime();
        }
        else
        {
            _tokenExpiry = DateTime.UtcNow.AddMinutes(55);
        }

        _cachedToken = token;
        logger.LogDebug("Refreshed GitHub installation token, expires {Expiry}", _tokenExpiry);
        return token;
    }

    private string CreateAppJwt()
    {
        var appId = configuration["GitHub:AppId"]
            ?? throw new InvalidOperationException("GitHub:AppId not configured.");
        var pemBase64 = configuration["GitHub:PrivateKeyPem"]
            ?? throw new InvalidOperationException("GitHub:PrivateKeyPem not configured.");

        var pemBytes = Convert.FromBase64String(pemBase64);
        var pemText = Encoding.UTF8.GetString(pemBytes);

        using var rsa = RSA.Create();
        rsa.ImportFromPem(pemText);

        var now = DateTimeOffset.UtcNow;
        var handler = new JsonWebTokenHandler();

        return handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = appId,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = now.AddMinutes(9).UtcDateTime,
            SigningCredentials = new SigningCredentials(new RsaSecurityKey(rsa.ExportParameters(true)), SecurityAlgorithms.RsaSha256)
        });
    }
}
