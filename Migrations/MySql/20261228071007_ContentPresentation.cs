using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace web_robotics.Migrations.MySql
{
    /// <inheritdoc />
    public partial class ContentPresentation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AuthorJobTitle",
                table: "du_an",
                type: "longtext",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AuthorOrganization",
                table: "du_an",
                type: "longtext",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RelatedDocumentUrl",
                table: "du_an",
                type: "longtext",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AuthorJobTitle",
                table: "bai_viet",
                type: "longtext",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AuthorOrganization",
                table: "bai_viet",
                type: "longtext",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CoverImageUrl",
                table: "bai_viet",
                type: "longtext",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RelatedDocumentUrl",
                table: "bai_viet",
                type: "longtext",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AuthorJobTitle",
                table: "du_an");

            migrationBuilder.DropColumn(
                name: "AuthorOrganization",
                table: "du_an");

            migrationBuilder.DropColumn(
                name: "RelatedDocumentUrl",
                table: "du_an");

            migrationBuilder.DropColumn(
                name: "AuthorJobTitle",
                table: "bai_viet");

            migrationBuilder.DropColumn(
                name: "AuthorOrganization",
                table: "bai_viet");

            migrationBuilder.DropColumn(
                name: "CoverImageUrl",
                table: "bai_viet");

            migrationBuilder.DropColumn(
                name: "RelatedDocumentUrl",
                table: "bai_viet");
        }
    }
}
