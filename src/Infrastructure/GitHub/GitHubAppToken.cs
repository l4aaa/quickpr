using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace QuickPR.Infrastructure.GitHub;

internal class GitHubAppToken(GitHubAppOptions options, TimeProvider time)
{
    private static readonly TimeSpan ClockDrift = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(9);

    public async Task<string> Create(CancellationToken cancellationToken)
    {
        using var key = RSA.Create();
        key.ImportFromPem(await File.ReadAllTextAsync(options.PrivateKeyPath, cancellationToken));

        var now = time.GetUtcNow();
        var unsigned = $"{Encode(new { alg = "RS256", typ = "JWT" })}.{Encode(new
        {
            iat = (now - ClockDrift).ToUnixTimeSeconds(),
            exp = (now + Lifetime).ToUnixTimeSeconds(),
            iss = options.AppId
        })}";
        var signature = key.SignData(
            Encoding.ASCII.GetBytes(unsigned), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

        return $"{unsigned}.{Base64Url.EncodeToString(signature)}";
    }

    private static string Encode<T>(T value) => Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(value));
}
