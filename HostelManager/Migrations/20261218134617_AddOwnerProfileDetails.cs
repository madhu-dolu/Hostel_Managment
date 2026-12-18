using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HostelManager.Migrations
{
    /// <inheritdoc />
    public partial class AddOwnerProfileDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AccountHolderName",
                table: "OwnerProfiles",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhoneNumber",
                table: "OwnerProfiles",
                type: "nvarchar(15)",
                maxLength: 15,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProfilePhotoFileName",
                table: "OwnerProfiles",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UpiQrFileName",
                table: "OwnerProfiles",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsAppNumber",
                table: "OwnerProfiles",
                type: "nvarchar(15)",
                maxLength: 15,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "WhatsAppSameAsPhone",
                table: "OwnerProfiles",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AccountHolderName",
                table: "OwnerProfiles");

            migrationBuilder.DropColumn(
                name: "PhoneNumber",
                table: "OwnerProfiles");

            migrationBuilder.DropColumn(
                name: "ProfilePhotoFileName",
                table: "OwnerProfiles");

            migrationBuilder.DropColumn(
                name: "UpiQrFileName",
                table: "OwnerProfiles");

            migrationBuilder.DropColumn(
                name: "WhatsAppNumber",
                table: "OwnerProfiles");

            migrationBuilder.DropColumn(
                name: "WhatsAppSameAsPhone",
                table: "OwnerProfiles");
        }
    }
}
