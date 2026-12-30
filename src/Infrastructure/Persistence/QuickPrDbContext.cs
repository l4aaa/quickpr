using Microsoft.EntityFrameworkCore;
using QuickPR.Domain.PullRequests;
using QuickPR.Domain.Repositories;
using QuickPR.Domain.Reviews;

namespace QuickPR.Infrastructure.Persistence;

internal class QuickPrDbContext(DbContextOptions<QuickPrDbContext> options) : DbContext(options)
{
    public DbSet<Repository> Repositories => Set<Repository>();

    public DbSet<PullRequest> PullRequests => Set<PullRequest>();

    public DbSet<Review> Reviews => Set<Review>();

    public DbSet<Finding> Findings => Set<Finding>();

    public DbSet<FindingFeedback> FindingFeedback => Set<FindingFeedback>();

    public DbSet<WebhookDelivery> WebhookDeliveries => Set<WebhookDelivery>();

    public DbSet<RepositorySettings> RepositorySettings => Set<RepositorySettings>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Repository>().Property(repository => repository.Id).ValueGeneratedNever();

        modelBuilder.Entity<RepositorySettings>(settings =>
        {
            settings.HasKey(s => s.RepositoryId);
            settings.Property(s => s.RepositoryId).ValueGeneratedNever();
            settings.Property(s => s.Strictness).HasConversion<string>();
            settings.Ignore(s => s.MinimumSeverity);
        });

        modelBuilder.Entity<PullRequest>(pullRequest =>
        {
            pullRequest.Property(p => p.Id).ValueGeneratedNever();
            pullRequest.HasOne<Repository>().WithMany().HasForeignKey(p => p.RepositoryId);
        });

        modelBuilder.Entity<Finding>(finding =>
        {
            finding.Property(f => f.Id).ValueGeneratedNever();
            finding.Property(f => f.Category).HasConversion<string>();
            finding.Property(f => f.Severity).HasConversion<string>();
            finding.HasOne<Review>().WithMany().HasForeignKey(f => f.ReviewId);
        });

        modelBuilder.Entity<FindingFeedback>(feedback =>
        {
            feedback.HasKey(f => new { f.FindingId, f.UserId });
            feedback.HasOne<Finding>().WithMany().HasForeignKey(f => f.FindingId);
        });

        modelBuilder.Entity<Review>(review =>
        {
            review.Property(r => r.Id).ValueGeneratedNever();
            review.Property(r => r.HeadSha);
            review.Ignore(r => r.IsFinished);
            review.Property(r => r.Status).HasConversion<string>();
            review.Property(r => r.SkipReason).HasConversion<string>();
            review.HasOne<PullRequest>().WithMany().HasForeignKey(r => r.PullRequestId);
            review.HasIndex(r => new { r.PullRequestId, r.HeadSha }).IsUnique();
        });
    }
}
