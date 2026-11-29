using System.Security.Cryptography;
using System.Text;

namespace QuickPR.Api.Features.Webhooks.ReceiveGitHubWebhook;

public static class GitHubSignature
{
    public static bool IsValid(string secret, byte[] body, string signature)
    {
        var expected = "sha256=" + Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body));

        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(signature));
    }
}
