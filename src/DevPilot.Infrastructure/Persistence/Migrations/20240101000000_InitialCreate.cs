using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DevPilot.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "IdempotencyRecords",
            columns: table => new
            {
                Key = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                ResponseJson = table.Column<string>(type: "text", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_IdempotencyRecords", x => x.Key));

        migrationBuilder.CreateTable(
            name: "RepositoryConfigs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                RepoFullName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                InstallationId = table.Column<long>(type: "bigint", nullable: false),
                AutoComment = table.Column<bool>(type: "boolean", nullable: false),
                Enabled = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_RepositoryConfigs", x => x.Id));

        migrationBuilder.CreateTable(
            name: "Reviews",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                RepoFullName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                PrNumber = table.Column<int>(type: "integer", nullable: false),
                CommitSha = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Status = table.Column<string>(type: "text", nullable: false),
                Summary = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                OverallScore = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_Reviews", x => x.Id));

        migrationBuilder.CreateTable(
            name: "Findings",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                FilePath = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                LineNumber = table.Column<int>(type: "integer", nullable: true),
                Category = table.Column<string>(type: "text", nullable: false),
                Severity = table.Column<string>(type: "text", nullable: false),
                Message = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                Suggestion = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Findings", x => x.Id);
                table.ForeignKey(
                    name: "FK_Findings_Reviews_ReviewId",
                    column: x => x.ReviewId,
                    principalTable: "Reviews",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Findings_ReviewId_Severity",
            table: "Findings",
            columns: new[] { "ReviewId", "Severity" });

        migrationBuilder.CreateIndex(
            name: "IX_RepositoryConfigs_RepoFullName",
            table: "RepositoryConfigs",
            column: "RepoFullName",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Reviews_RepoFullName_PrNumber_CommitSha",
            table: "Reviews",
            columns: new[] { "RepoFullName", "PrNumber", "CommitSha" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Findings");
        migrationBuilder.DropTable(name: "Reviews");
        migrationBuilder.DropTable(name: "RepositoryConfigs");
        migrationBuilder.DropTable(name: "IdempotencyRecords");
    }
}
