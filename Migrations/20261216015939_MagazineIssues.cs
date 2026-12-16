using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace web_robotics.Migrations
{
    /// <inheritdoc />
    public partial class MagazineIssues : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MagazineIssues",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Number = table.Column<int>(type: "INTEGER", nullable: false),
                    Topic = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Editor = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    Introduction = table.Column<string>(type: "TEXT", maxLength: 10000, nullable: false),
                    ReleaseDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    IsPublished = table.Column<bool>(type: "INTEGER", nullable: false),
                    Version = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MagazineIssues", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MagazineCovers",
                columns: table => new
                {
                    MagazineIssueId = table.Column<int>(type: "INTEGER", nullable: false),
                    ContentType = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Bytes = table.Column<byte[]>(type: "BLOB", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MagazineCovers", x => x.MagazineIssueId);
                    table.ForeignKey(
                        name: "FK_MagazineCovers_MagazineIssues_MagazineIssueId",
                        column: x => x.MagazineIssueId,
                        principalTable: "MagazineIssues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MagazineEntries",
                columns: table => new
                {
                    MagazineIssueId = table.Column<int>(type: "INTEGER", nullable: false),
                    ArticleId = table.Column<int>(type: "INTEGER", nullable: false),
                    Position = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MagazineEntries", x => new { x.MagazineIssueId, x.ArticleId });
                    table.ForeignKey(
                        name: "FK_MagazineEntries_Articles_ArticleId",
                        column: x => x.ArticleId,
                        principalTable: "Articles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MagazineEntries_MagazineIssues_MagazineIssueId",
                        column: x => x.MagazineIssueId,
                        principalTable: "MagazineIssues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MagazineEntries_ArticleId",
                table: "MagazineEntries",
                column: "ArticleId");

            migrationBuilder.CreateIndex(
                name: "IX_MagazineIssues_IsPublished_ReleaseDate",
                table: "MagazineIssues",
                columns: new[] { "IsPublished", "ReleaseDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MagazineCovers");

            migrationBuilder.DropTable(
                name: "MagazineEntries");

            migrationBuilder.DropTable(
                name: "MagazineIssues");
        }
    }
}
