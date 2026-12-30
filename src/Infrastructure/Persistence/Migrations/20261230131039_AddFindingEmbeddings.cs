using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261230131039_AddFindingEmbeddings : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE EXTENSION IF NOT EXISTS vector;

            CREATE TABLE "FindingEmbeddings" (
                "FindingId" uuid PRIMARY KEY REFERENCES "Findings" ("Id") ON DELETE CASCADE,
                "Embedding" vector(768) NOT NULL
            );
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "FindingEmbeddings");
    }
}
