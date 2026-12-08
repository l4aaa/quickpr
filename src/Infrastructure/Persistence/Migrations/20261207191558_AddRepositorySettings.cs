using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261207191558_AddRepositorySettings : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "RepositorySettings",
            columns: table => new
            {
                RepositoryId = table.Column<long>(type: "bigint", nullable: false),
                Strictness = table.Column<string>(type: "text", nullable: false),
                IgnoredPaths = table.Column<string[]>(type: "text[]", nullable: false),
                CustomInstructions = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RepositorySettings", x => x.RepositoryId);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "RepositorySettings");
    }
}
