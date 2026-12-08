namespace QuickPR.Application.Features.Repositories.GetInstallUrl;

public class GetInstallUrlHandler(IAppInstallUrl appInstallUrl)
{
    public async Task<InstallUrl> Handle(GetInstallUrlQuery query, CancellationToken cancellationToken) =>
        new(await appInstallUrl.Get(cancellationToken));
}
