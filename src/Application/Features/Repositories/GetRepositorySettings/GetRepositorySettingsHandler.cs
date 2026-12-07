using QuickPR.Application.Features.Repositories.Shared;
using QuickPR.Domain.Repositories;

namespace QuickPR.Application.Features.Repositories.GetRepositorySettings;

public class GetRepositorySettingsHandler(IRepositoryAccess access, IRepositorySettingsStore store)
{
    public async Task<RepositorySettingsView?> Handle(
        GetRepositorySettingsQuery query, CancellationToken cancellationToken)
    {
        if (!await access.CanAdminister(query.UserAccessToken, query.RepositoryId, cancellationToken))
        {
            return null;
        }

        var settings = await store.Find(query.RepositoryId, cancellationToken)
                       ?? new RepositorySettings(query.RepositoryId);

        return new RepositorySettingsView(settings.Strictness, settings.IgnoredPaths, settings.CustomInstructions);
    }
}
