using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace QuickPR.Infrastructure.Persistence;

internal class QuickPrDbContextFactory : IDesignTimeDbContextFactory<QuickPrDbContext>
{
    public QuickPrDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<QuickPrDbContext>().UseNpgsql().Options);
}
