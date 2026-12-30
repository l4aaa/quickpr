using System.Globalization;
using System.Net;
using Octokit;

namespace QuickPR.Infrastructure.GitHub;

internal static class GitHubRateLimit
{
    private static readonly TimeSpan Shortest = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan Unspecified = TimeSpan.FromMinutes(1);

    public static TimeSpan? WaitAfter(ApiException exception, DateTimeOffset now)
    {
        if (exception.StatusCode is not (HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests))
        {
            return null;
        }

        if (Header(exception, "retry-after") is { } seconds)
        {
            return AtLeastShortest(TimeSpan.FromSeconds(seconds));
        }

        if (Header(exception, "x-ratelimit-remaining") == 0 && Header(exception, "x-ratelimit-reset") is { } reset)
        {
            return AtLeastShortest(DateTimeOffset.FromUnixTimeSeconds(reset) - now);
        }

        return exception.StatusCode == HttpStatusCode.TooManyRequests
               || exception is SecondaryRateLimitExceededException or AbuseException
            ? Unspecified
            : null;
    }

    private static long? Header(ApiException exception, string name)
    {
        var value = exception.HttpResponse?.Headers
            .FirstOrDefault(header => header.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Value;

        return long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;
    }

    private static TimeSpan AtLeastShortest(TimeSpan wait) => wait > Shortest ? wait : Shortest;
}
