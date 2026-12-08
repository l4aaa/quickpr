namespace QuickPR.Application.Features.Repositories.GetInstallUrl;

public interface IAppInstallUrl
{
    Task<string> Get(CancellationToken cancellationToken);
}
