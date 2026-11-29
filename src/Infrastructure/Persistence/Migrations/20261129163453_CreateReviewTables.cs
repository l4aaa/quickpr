using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261129163453_CreateReviewTables : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Repositories",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false),
                FullName = table.Column<string>(type: "text", nullable: false),
                InstallationId = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Repositories", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "WebhookDeliveries",
            columns: table => new
            {
                Id = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WebhookDeliveries", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "PullRequests",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false),
                RepositoryId = table.Column<long>(type: "bigint", nullable: false),
                Number = table.Column<int>(type: "integer", nullable: false),
                Title = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PullRequests", x => x.Id);
                table.ForeignKey(
                    name: "FK_PullRequests_Repositories_RepositoryId",
                    column: x => x.RepositoryId,
                    principalTable: "Repositories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Reviews",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                PullRequestId = table.Column<long>(type: "bigint", nullable: false),
                HeadSha = table.Column<string>(type: "text", nullable: false),
                Status = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Reviews", x => x.Id);
                table.ForeignKey(
                    name: "FK_Reviews_PullRequests_PullRequestId",
                    column: x => x.PullRequestId,
                    principalTable: "PullRequests",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_PullRequests_RepositoryId",
            table: "PullRequests",
            column: "RepositoryId");

        migrationBuilder.CreateIndex(
            name: "IX_Reviews_PullRequestId_HeadSha",
            table: "Reviews",
            columns: new[] { "PullRequestId", "HeadSha" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Reviews");

        migrationBuilder.DropTable(
            name: "WebhookDeliveries");

        migrationBuilder.DropTable(
            name: "PullRequests");

        migrationBuilder.DropTable(
            name: "Repositories");
    }
}
