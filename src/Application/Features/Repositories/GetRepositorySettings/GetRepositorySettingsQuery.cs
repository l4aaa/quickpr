namespace QuickPR.Application.Features.Repositories.GetRepositorySettings;

public record GetRepositorySettingsQuery(string UserAccessToken, long RepositoryId);
