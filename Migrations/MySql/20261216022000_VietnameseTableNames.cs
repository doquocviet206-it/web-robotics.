using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace web_robotics.Migrations.MySql
{
    /// <inheritdoc />
    public partial class VietnameseTableNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ArticleComments_ArticleComments_ParentCommentId",
                table: "ArticleComments");

            migrationBuilder.DropForeignKey(
                name: "FK_ArticleComments_Articles_ArticleId",
                table: "ArticleComments");

            migrationBuilder.DropForeignKey(
                name: "FK_MagazineCovers_MagazineIssues_MagazineIssueId",
                table: "MagazineCovers");

            migrationBuilder.DropForeignKey(
                name: "FK_MagazineEntries_Articles_ArticleId",
                table: "MagazineEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_MagazineEntries_MagazineIssues_MagazineIssueId",
                table: "MagazineEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_Profiles_Accounts_AccountId",
                table: "Profiles");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectComments_ProjectComments_ParentCommentId",
                table: "ProjectComments");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectComments_Projects_ProjectId",
                table: "ProjectComments");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectDrafts_Projects_ProjectId",
                table: "ProjectDrafts");

            migrationBuilder.RenameTable(
                name: "SeedHistory",
                newName: "lich_su_khoi_tao");

            migrationBuilder.RenameTable(
                name: "Publications",
                newName: "cong_bo_khoa_hoc");

            migrationBuilder.RenameTable(
                name: "Projects",
                newName: "du_an");

            migrationBuilder.RenameTable(
                name: "ProjectDrafts",
                newName: "ban_nhap_du_an");

            migrationBuilder.RenameTable(
                name: "ProjectComments",
                newName: "binh_luan_du_an");

            migrationBuilder.RenameTable(
                name: "Profiles",
                newName: "ho_so_nguoi_dung");

            migrationBuilder.RenameTable(
                name: "Members",
                newName: "thanh_vien");

            migrationBuilder.RenameTable(
                name: "MagazineIssues",
                newName: "so_tap_chi");

            migrationBuilder.RenameTable(
                name: "MagazineEntries",
                newName: "bai_viet_trong_so");

            migrationBuilder.RenameTable(
                name: "MagazineCovers",
                newName: "anh_bia_tap_chi");

            migrationBuilder.RenameTable(
                name: "Documents",
                newName: "tai_lieu");

            migrationBuilder.RenameTable(
                name: "Articles",
                newName: "bai_viet");

            migrationBuilder.RenameTable(
                name: "ArticleComments",
                newName: "binh_luan_bai_viet");

            migrationBuilder.RenameTable(
                name: "Accounts",
                newName: "tai_khoan");

            migrationBuilder.RenameIndex(
                name: "IX_Publications_Year",
                table: "cong_bo_khoa_hoc",
                newName: "IX_cong_bo_khoa_hoc_Year");

            migrationBuilder.RenameIndex(
                name: "IX_Projects_Slug",
                table: "du_an",
                newName: "IX_du_an_Slug");

            migrationBuilder.RenameIndex(
                name: "IX_Projects_Category",
                table: "du_an",
                newName: "IX_du_an_Category");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectDrafts_ProjectId",
                table: "ban_nhap_du_an",
                newName: "IX_ban_nhap_du_an_ProjectId");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectComments_ProjectId_CreatedAtUtc",
                table: "binh_luan_du_an",
                newName: "IX_binh_luan_du_an_ProjectId_CreatedAtUtc");

            migrationBuilder.RenameIndex(
                name: "IX_ProjectComments_ParentCommentId",
                table: "binh_luan_du_an",
                newName: "IX_binh_luan_du_an_ParentCommentId");

            migrationBuilder.RenameIndex(
                name: "IX_MagazineIssues_IsPublished_ReleaseDate",
                table: "so_tap_chi",
                newName: "IX_so_tap_chi_IsPublished_ReleaseDate");

            migrationBuilder.RenameIndex(
                name: "IX_MagazineEntries_ArticleId",
                table: "bai_viet_trong_so",
                newName: "IX_bai_viet_trong_so_ArticleId");

            migrationBuilder.RenameIndex(
                name: "IX_Documents_Category",
                table: "tai_lieu",
                newName: "IX_tai_lieu_Category");

            migrationBuilder.RenameIndex(
                name: "IX_Articles_SubmittedById_Id",
                table: "bai_viet",
                newName: "IX_bai_viet_SubmittedById_Id");

            migrationBuilder.RenameIndex(
                name: "IX_Articles_Slug",
                table: "bai_viet",
                newName: "IX_bai_viet_Slug");

            migrationBuilder.RenameIndex(
                name: "IX_Articles_ReviewStatus_Id",
                table: "bai_viet",
                newName: "IX_bai_viet_ReviewStatus_Id");

            migrationBuilder.RenameIndex(
                name: "IX_Articles_Category",
                table: "bai_viet",
                newName: "IX_bai_viet_Category");

            migrationBuilder.RenameIndex(
                name: "IX_ArticleComments_ParentCommentId",
                table: "binh_luan_bai_viet",
                newName: "IX_binh_luan_bai_viet_ParentCommentId");

            migrationBuilder.RenameIndex(
                name: "IX_ArticleComments_ArticleId_CreatedAtUtc",
                table: "binh_luan_bai_viet",
                newName: "IX_binh_luan_bai_viet_ArticleId_CreatedAtUtc");

            migrationBuilder.RenameIndex(
                name: "IX_Accounts_NormalizedUsername",
                table: "tai_khoan",
                newName: "IX_tai_khoan_NormalizedUsername");

            migrationBuilder.RenameIndex(
                name: "IX_Accounts_GoogleSubject",
                table: "tai_khoan",
                newName: "IX_tai_khoan_GoogleSubject");

            migrationBuilder.AddForeignKey(
                name: "FK_anh_bia_tap_chi_so_tap_chi_MagazineIssueId",
                table: "anh_bia_tap_chi",
                column: "MagazineIssueId",
                principalTable: "so_tap_chi",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_bai_viet_trong_so_bai_viet_ArticleId",
                table: "bai_viet_trong_so",
                column: "ArticleId",
                principalTable: "bai_viet",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_bai_viet_trong_so_so_tap_chi_MagazineIssueId",
                table: "bai_viet_trong_so",
                column: "MagazineIssueId",
                principalTable: "so_tap_chi",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ban_nhap_du_an_du_an_ProjectId",
                table: "ban_nhap_du_an",
                column: "ProjectId",
                principalTable: "du_an",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_binh_luan_bai_viet_bai_viet_ArticleId",
                table: "binh_luan_bai_viet",
                column: "ArticleId",
                principalTable: "bai_viet",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_binh_luan_bai_viet_binh_luan_bai_viet_ParentCommentId",
                table: "binh_luan_bai_viet",
                column: "ParentCommentId",
                principalTable: "binh_luan_bai_viet",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_binh_luan_du_an_binh_luan_du_an_ParentCommentId",
                table: "binh_luan_du_an",
                column: "ParentCommentId",
                principalTable: "binh_luan_du_an",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_binh_luan_du_an_du_an_ProjectId",
                table: "binh_luan_du_an",
                column: "ProjectId",
                principalTable: "du_an",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ho_so_nguoi_dung_tai_khoan_AccountId",
                table: "ho_so_nguoi_dung",
                column: "AccountId",
                principalTable: "tai_khoan",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_anh_bia_tap_chi_so_tap_chi_MagazineIssueId",
                table: "anh_bia_tap_chi");

            migrationBuilder.DropForeignKey(
                name: "FK_bai_viet_trong_so_bai_viet_ArticleId",
                table: "bai_viet_trong_so");

            migrationBuilder.DropForeignKey(
                name: "FK_bai_viet_trong_so_so_tap_chi_MagazineIssueId",
                table: "bai_viet_trong_so");

            migrationBuilder.DropForeignKey(
                name: "FK_ban_nhap_du_an_du_an_ProjectId",
                table: "ban_nhap_du_an");

            migrationBuilder.DropForeignKey(
                name: "FK_binh_luan_bai_viet_bai_viet_ArticleId",
                table: "binh_luan_bai_viet");

            migrationBuilder.DropForeignKey(
                name: "FK_binh_luan_bai_viet_binh_luan_bai_viet_ParentCommentId",
                table: "binh_luan_bai_viet");

            migrationBuilder.DropForeignKey(
                name: "FK_binh_luan_du_an_binh_luan_du_an_ParentCommentId",
                table: "binh_luan_du_an");

            migrationBuilder.DropForeignKey(
                name: "FK_binh_luan_du_an_du_an_ProjectId",
                table: "binh_luan_du_an");

            migrationBuilder.DropForeignKey(
                name: "FK_ho_so_nguoi_dung_tai_khoan_AccountId",
                table: "ho_so_nguoi_dung");

            migrationBuilder.RenameTable(
                name: "thanh_vien",
                newName: "Members");

            migrationBuilder.RenameTable(
                name: "tai_lieu",
                newName: "Documents");

            migrationBuilder.RenameTable(
                name: "tai_khoan",
                newName: "Accounts");

            migrationBuilder.RenameTable(
                name: "so_tap_chi",
                newName: "MagazineIssues");

            migrationBuilder.RenameTable(
                name: "lich_su_khoi_tao",
                newName: "SeedHistory");

            migrationBuilder.RenameTable(
                name: "ho_so_nguoi_dung",
                newName: "Profiles");

            migrationBuilder.RenameTable(
                name: "du_an",
                newName: "Projects");

            migrationBuilder.RenameTable(
                name: "cong_bo_khoa_hoc",
                newName: "Publications");

            migrationBuilder.RenameTable(
                name: "binh_luan_du_an",
                newName: "ProjectComments");

            migrationBuilder.RenameTable(
                name: "binh_luan_bai_viet",
                newName: "ArticleComments");

            migrationBuilder.RenameTable(
                name: "ban_nhap_du_an",
                newName: "ProjectDrafts");

            migrationBuilder.RenameTable(
                name: "bai_viet_trong_so",
                newName: "MagazineEntries");

            migrationBuilder.RenameTable(
                name: "bai_viet",
                newName: "Articles");

            migrationBuilder.RenameTable(
                name: "anh_bia_tap_chi",
                newName: "MagazineCovers");

            migrationBuilder.RenameIndex(
                name: "IX_tai_lieu_Category",
                table: "Documents",
                newName: "IX_Documents_Category");

            migrationBuilder.RenameIndex(
                name: "IX_tai_khoan_NormalizedUsername",
                table: "Accounts",
                newName: "IX_Accounts_NormalizedUsername");

            migrationBuilder.RenameIndex(
                name: "IX_tai_khoan_GoogleSubject",
                table: "Accounts",
                newName: "IX_Accounts_GoogleSubject");

            migrationBuilder.RenameIndex(
                name: "IX_so_tap_chi_IsPublished_ReleaseDate",
                table: "MagazineIssues",
                newName: "IX_MagazineIssues_IsPublished_ReleaseDate");

            migrationBuilder.RenameIndex(
                name: "IX_du_an_Slug",
                table: "Projects",
                newName: "IX_Projects_Slug");

            migrationBuilder.RenameIndex(
                name: "IX_du_an_Category",
                table: "Projects",
                newName: "IX_Projects_Category");

            migrationBuilder.RenameIndex(
                name: "IX_cong_bo_khoa_hoc_Year",
                table: "Publications",
                newName: "IX_Publications_Year");

            migrationBuilder.RenameIndex(
                name: "IX_binh_luan_du_an_ProjectId_CreatedAtUtc",
                table: "ProjectComments",
                newName: "IX_ProjectComments_ProjectId_CreatedAtUtc");

            migrationBuilder.RenameIndex(
                name: "IX_binh_luan_du_an_ParentCommentId",
                table: "ProjectComments",
                newName: "IX_ProjectComments_ParentCommentId");

            migrationBuilder.RenameIndex(
                name: "IX_binh_luan_bai_viet_ParentCommentId",
                table: "ArticleComments",
                newName: "IX_ArticleComments_ParentCommentId");

            migrationBuilder.RenameIndex(
                name: "IX_binh_luan_bai_viet_ArticleId_CreatedAtUtc",
                table: "ArticleComments",
                newName: "IX_ArticleComments_ArticleId_CreatedAtUtc");

            migrationBuilder.RenameIndex(
                name: "IX_ban_nhap_du_an_ProjectId",
                table: "ProjectDrafts",
                newName: "IX_ProjectDrafts_ProjectId");

            migrationBuilder.RenameIndex(
                name: "IX_bai_viet_trong_so_ArticleId",
                table: "MagazineEntries",
                newName: "IX_MagazineEntries_ArticleId");

            migrationBuilder.RenameIndex(
                name: "IX_bai_viet_SubmittedById_Id",
                table: "Articles",
                newName: "IX_Articles_SubmittedById_Id");

            migrationBuilder.RenameIndex(
                name: "IX_bai_viet_Slug",
                table: "Articles",
                newName: "IX_Articles_Slug");

            migrationBuilder.RenameIndex(
                name: "IX_bai_viet_ReviewStatus_Id",
                table: "Articles",
                newName: "IX_Articles_ReviewStatus_Id");

            migrationBuilder.RenameIndex(
                name: "IX_bai_viet_Category",
                table: "Articles",
                newName: "IX_Articles_Category");

            migrationBuilder.AddForeignKey(
                name: "FK_ArticleComments_ArticleComments_ParentCommentId",
                table: "ArticleComments",
                column: "ParentCommentId",
                principalTable: "ArticleComments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ArticleComments_Articles_ArticleId",
                table: "ArticleComments",
                column: "ArticleId",
                principalTable: "Articles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_MagazineCovers_MagazineIssues_MagazineIssueId",
                table: "MagazineCovers",
                column: "MagazineIssueId",
                principalTable: "MagazineIssues",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_MagazineEntries_Articles_ArticleId",
                table: "MagazineEntries",
                column: "ArticleId",
                principalTable: "Articles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_MagazineEntries_MagazineIssues_MagazineIssueId",
                table: "MagazineEntries",
                column: "MagazineIssueId",
                principalTable: "MagazineIssues",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Profiles_Accounts_AccountId",
                table: "Profiles",
                column: "AccountId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectComments_ProjectComments_ParentCommentId",
                table: "ProjectComments",
                column: "ParentCommentId",
                principalTable: "ProjectComments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectComments_Projects_ProjectId",
                table: "ProjectComments",
                column: "ProjectId",
                principalTable: "Projects",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectDrafts_Projects_ProjectId",
                table: "ProjectDrafts",
                column: "ProjectId",
                principalTable: "Projects",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
