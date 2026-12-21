using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HostelManager.Migrations
{
    /// <inheritdoc />
    public partial class AddHostelType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "HostelType",
                table: "Hostels",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HostelType",
                table: "Hostels");
        }
    }
}
