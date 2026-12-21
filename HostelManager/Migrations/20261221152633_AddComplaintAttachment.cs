using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HostelManager.Migrations
{
    /// <inheritdoc />
    public partial class AddComplaintAttachment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AttachmentFileName",
                table: "Complaints",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentType",
                table: "Complaints",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AttachmentFileName",
                table: "Complaints");

            migrationBuilder.DropColumn(
                name: "AttachmentType",
                table: "Complaints");
        }
    }
}
