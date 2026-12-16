using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace web_robotics.Migrations.MySql
{
    /// <inheritdoc />
    public partial class PersonalProfile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "Avatar",
                table: "ho_so_nguoi_dung",
                type: "longblob",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AvatarType",
                table: "ho_so_nguoi_dung",
                type: "varchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Biography",
                table: "ho_so_nguoi_dung",
                type: "varchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Organization",
                table: "ho_so_nguoi_dung",
                type: "varchar(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Avatar",
                table: "ho_so_nguoi_dung");

            migrationBuilder.DropColumn(
                name: "AvatarType",
                table: "ho_so_nguoi_dung");

            migrationBuilder.DropColumn(
                name: "Biography",
                table: "ho_so_nguoi_dung");

            migrationBuilder.DropColumn(
                name: "Organization",
                table: "ho_so_nguoi_dung");
        }
    }
}
