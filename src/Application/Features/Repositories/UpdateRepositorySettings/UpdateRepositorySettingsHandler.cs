using QuickPR.Application.Features.Repositories.Shared;
using QuickPR.Domain.Repositories;

namespace QuickPR.Application.Features.Repositories.UpdateRepositorySettings;

public class UpdateRepositorySettingsHandler(IRepositoryAccess access, IRepositorySettingsStore store)
{
    public async Task<UpdateRepositorySettingsResult> Handle(
        UpdateRepositorySettingsCommand command, CancellationToken cancellationToken)
    {
        if (!await access.CanAdminister(command.UserAccessToken, command.RepositoryId, cancellationToken))
        {
            return UpdateRepositorySettingsResult.Forbidden;
        }

        var settings = await store.Find(command.RepositoryId, cancellationToken);
        if (settings is null)
        {
            settings = new RepositorySettings(command.RepositoryId);
            store.Add(settings);
        }

        if (!settings.Update(command.Strictness, command.IgnoredPaths, command.CustomInstructions))
        {
            return UpdateRepositorySettingsResult.Invalid;
        }

        await store.Save(cancellationToken);
        return UpdateRepositorySettingsResult.Updated;
    }
}
