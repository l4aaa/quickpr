using System.Text.Json;
using QuickPR.Application.Features.Repositories.RecordInstalledRepositories;
using QuickPR.Domain.Repositories;

namespace QuickPR.Api.Features.Webhooks.ReceiveGitHubWebhook;

public record InstallationEvent(
    string Action,
    InstallationEvent.InstallationData Installation,
    IReadOnlyList<InstallationEvent.RepositoryData>? Repositories = null,
    IReadOnlyList<InstallationEvent.RepositoryData>? RepositoriesAdded = null)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    public static InstallationEvent? Parse(byte[] body)
    {
        try
        {
            return JsonSerializer.Deserialize<InstallationEvent>(body, Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public RecordInstalledRepositoriesCommand ToCommand()
    {
        var installed = Action switch
        {
            "created" => Repositories,
            "added" => RepositoriesAdded,
            _ => null
        };

        return new(
        [
            .. (installed ?? []).Select(repository =>
                new Repository(repository.Id, repository.FullName, Installation.Id))
        ]);
    }

    public record InstallationData(long Id);

    public record RepositoryData(long Id, string FullName);
}
