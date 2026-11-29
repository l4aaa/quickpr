using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.DataProtection;

namespace QuickPR.Api.Authentication;

public static class GitHubAuthentication
{
    public const string Scheme = "GitHub";

    private static readonly TimeSpan DefaultSessionLifetime = TimeSpan.FromHours(8);

    public static void AddGitHubAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var clientId = Required(configuration, "GitHub:ClientId");
        var clientSecret = Required(configuration, "GitHub:ClientSecret");

        var dataProtection = services.AddDataProtection().SetApplicationName("QuickPR");
        if (configuration["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
        {
            dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));
        }

        services.AddAuthorization();
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(ConfigureSessionCookie)
            .AddOAuth(Scheme, options =>
            {
                options.ClientId = clientId;
                options.ClientSecret = clientSecret;
                ConfigureGitHub(options);
            });
    }

    private static void ConfigureSessionCookie(CookieAuthenticationOptions options)
    {
        options.Cookie.Name = "quickpr-session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.SlidingExpiration = false;
        options.Events.OnRedirectToLogin = context => SetStatus(context.Response, StatusCodes.Status401Unauthorized);
        options.Events.OnRedirectToAccessDenied = context => SetStatus(context.Response, StatusCodes.Status403Forbidden);
    }

    private static void ConfigureGitHub(OAuthOptions options)
    {
        options.AuthorizationEndpoint = "https://github.com/login/oauth/authorize";
        options.TokenEndpoint = "https://github.com/login/oauth/access_token";
        options.UserInformationEndpoint = "https://api.github.com/user";
        options.CallbackPath = "/api/auth/callback";
        options.UsePkce = true;
        options.CorrelationCookie.SameSite = SameSiteMode.Lax;
        options.ClaimActions.MapJsonKey(ClaimTypes.NameIdentifier, "id");
        options.ClaimActions.MapJsonKey(ClaimTypes.Name, "login");
        options.Events.OnCreatingTicket = CreateSession;
        options.Events.OnRemoteFailure = HandleFailure;
    }

    private static async Task CreateSession(OAuthCreatingTicketContext context)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, context.Options.UserInformationEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", context.AccessToken);
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("QuickPR", null));

        using var response = await context.Backchannel.SendAsync(request, context.HttpContext.RequestAborted);
        response.EnsureSuccessStatusCode();

        using var user = JsonDocument.Parse(await response.Content.ReadAsStringAsync(context.HttpContext.RequestAborted));
        context.RunClaimActions(user.RootElement);

        context.Properties.StoreTokens([new AuthenticationToken { Name = "access_token", Value = context.AccessToken! }]);
        context.Properties.IsPersistent = true;
        context.Properties.ExpiresUtc = DateTimeOffset.UtcNow + (context.ExpiresIn ?? DefaultSessionLifetime);
    }

    private static Task HandleFailure(RemoteFailureContext context)
    {
        var startedElsewhere = string.IsNullOrEmpty(context.Request.Query["state"]);
        context.Response.Redirect(startedElsewhere ? "/api/auth/login" : "/?signIn=failed");
        context.HandleResponse();
        return Task.CompletedTask;
    }

    private static Task SetStatus(HttpResponse response, int statusCode)
    {
        response.StatusCode = statusCode;
        return Task.CompletedTask;
    }

    private static string Required(IConfiguration configuration, string key) =>
        configuration[key] is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"{key} is not configured");
}
