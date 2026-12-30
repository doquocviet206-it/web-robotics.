using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace web_robotics.Migrations.MySql
{
    /// <inheritdoc />
    public partial class ProjectWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ContentVersion",
                table: "du_an",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Progress",
                table: "du_an",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "PublishUtc",
                table: "du_an",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResearchTeam",
                table: "du_an",
                type: "longtext",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ViewCount",
                table: "du_an",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.Sql("UPDATE du_an SET Progress = 100 WHERE IsCompletedProduct = 1 OR Status = 'Đã hoàn thành';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContentVersion",
                table: "du_an");

            migrationBuilder.DropColumn(
                name: "Progress",
                table: "du_an");

            migrationBuilder.DropColumn(
                name: "PublishUtc",
                table: "du_an");

            migrationBuilder.DropColumn(
                name: "ResearchTeam",
                table: "du_an");

            migrationBuilder.DropColumn(
                name: "ViewCount",
                table: "du_an");
        }
    }
}
