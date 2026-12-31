using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace web_robotics.Migrations.MySql
{
    /// <inheritdoc />
    public partial class EnglishTranslationCache : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ban_dich_tieng_anh",
                columns: table => new
                {
                    SourceHash = table.Column<string>(type: "char(64)", nullable: false),
                    English = table.Column<string>(type: "longtext", nullable: false),
                    Provider = table.Column<string>(type: "varchar(128)", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ban_dich_tieng_anh", x => x.SourceHash);
                })
                .Annotation("MySQL:Charset", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ban_dich_tieng_anh");
        }
    }
}
