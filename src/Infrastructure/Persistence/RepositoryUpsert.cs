using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using QuickPR.Domain.Repositories;

namespace QuickPR.Infrastructure.Persistence;

internal static class RepositoryUpsert
{
    public static Task UpsertRepository(
        this DatabaseFacade database, Repository repository, CancellationToken cancellationToken) =>
        database.ExecuteSqlAsync($"""
            INSERT INTO "Repositories" ("Id", "FullName", "InstallationId")
            VALUES ({repository.Id}, {repository.FullName}, {repository.InstallationId})
            ON CONFLICT ("Id") DO UPDATE
            SET "FullName" = excluded."FullName", "InstallationId" = excluded."InstallationId"
            """, cancellationToken);
}
