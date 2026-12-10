using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OpenChatAgents.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSkillSources : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsImported",
                table: "skills",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "SourceUrl",
                table: "skills",
                type: "character varying(2048)",
                maxLength: 2048,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "skill_sources",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    RepoUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_skill_sources", x => x.Id);
                    table.ForeignKey(
                        name: "FK_skill_sources_users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_skill_sources_CreatedByUserId",
                table: "skill_sources",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_skill_sources_RepoUrl",
                table: "skill_sources",
                column: "RepoUrl",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "skill_sources");

            migrationBuilder.DropColumn(
                name: "IsImported",
                table: "skills");

            migrationBuilder.DropColumn(
                name: "SourceUrl",
                table: "skills");
        }
    }
}
