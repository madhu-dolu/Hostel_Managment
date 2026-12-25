using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HostelManager.Migrations
{
    /// <inheritdoc />
    public partial class AddResidentAccountMembership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HostelMemberships",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LegacyStudentId = table.Column<int>(type: "int", nullable: true),
                    HostelId = table.Column<int>(type: "int", nullable: false),
                    RoomId = table.Column<int>(type: "int", nullable: false),
                    BedId = table.Column<int>(type: "int", nullable: true),
                    JoiningDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VacatingDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    MonthlyFee = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HostelMemberships", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HostelMemberships_Beds_BedId",
                        column: x => x.BedId,
                        principalTable: "Beds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelMemberships_Hostels_HostelId",
                        column: x => x.HostelId,
                        principalTable: "Hostels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelMemberships_Rooms_RoomId",
                        column: x => x.RoomId,
                        principalTable: "Rooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelMemberships_Students_LegacyStudentId",
                        column: x => x.LegacyStudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ResidentInvitations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OwnerId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HostelId = table.Column<int>(type: "int", nullable: false),
                    RoomId = table.Column<int>(type: "int", nullable: false),
                    BedId = table.Column<int>(type: "int", nullable: false),
                    IntendedName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IntendedEmail = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    IntendedPhone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    TargetUserId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProposedJoiningDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MonthlyFee = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    OptionalKeyDepositAmount = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    KeyDepositCollected = table.Column<bool>(type: "bit", nullable: false),
                    KeyDepositNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TokenHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ClaimedByUserId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ClaimedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ConfirmedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResidentInvitations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ResidentInvitations_Beds_BedId",
                        column: x => x.BedId,
                        principalTable: "Beds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ResidentInvitations_Hostels_HostelId",
                        column: x => x.HostelId,
                        principalTable: "Hostels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ResidentInvitations_Rooms_RoomId",
                        column: x => x.RoomId,
                        principalTable: "Rooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ResidentProfiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    PhoneNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsEmailVerified = table.Column<bool>(type: "bit", nullable: false),
                    IsPhoneVerified = table.Column<bool>(type: "bit", nullable: false),
                    AccountCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResidentProfiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ResidentProfiles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KeyDepositRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    HostelMembershipId = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    IsCollected = table.Column<bool>(type: "bit", nullable: false),
                    CollectedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RefundStatus = table.Column<int>(type: "int", nullable: false),
                    RefundedAmount = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    RefundDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Remarks = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KeyDepositRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KeyDepositRecords_HostelMemberships_HostelMembershipId",
                        column: x => x.HostelMembershipId,
                        principalTable: "HostelMemberships",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ResidentComplaints",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HostelId = table.Column<int>(type: "int", nullable: false),
                    HostelMembershipId = table.Column<int>(type: "int", nullable: true),
                    Category = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    OwnerReply = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RepliedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AttachmentFileName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    AttachmentType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResidentComplaints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ResidentComplaints_HostelMemberships_HostelMembershipId",
                        column: x => x.HostelMembershipId,
                        principalTable: "HostelMemberships",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ResidentComplaints_Hostels_HostelId",
                        column: x => x.HostelId,
                        principalTable: "Hostels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ResidentFeedbacks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HostelId = table.Column<int>(type: "int", nullable: false),
                    HostelMembershipId = table.Column<int>(type: "int", nullable: true),
                    Rating = table.Column<int>(type: "int", nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsHiddenByOwner = table.Column<bool>(type: "bit", nullable: false),
                    HiddenAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResidentFeedbacks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ResidentFeedbacks_HostelMemberships_HostelMembershipId",
                        column: x => x.HostelMembershipId,
                        principalTable: "HostelMemberships",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ResidentFeedbacks_Hostels_HostelId",
                        column: x => x.HostelId,
                        principalTable: "Hostels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HostelMemberships_BedId",
                table: "HostelMemberships",
                column: "BedId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelMemberships_HostelId",
                table: "HostelMemberships",
                column: "HostelId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelMemberships_LegacyStudentId",
                table: "HostelMemberships",
                column: "LegacyStudentId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelMemberships_RoomId",
                table: "HostelMemberships",
                column: "RoomId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelMemberships_UserId_Status",
                table: "HostelMemberships",
                columns: new[] { "UserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_KeyDepositRecords_HostelMembershipId",
                table: "KeyDepositRecords",
                column: "HostelMembershipId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ResidentComplaints_HostelId",
                table: "ResidentComplaints",
                column: "HostelId");

            migrationBuilder.CreateIndex(
                name: "IX_ResidentComplaints_HostelMembershipId",
                table: "ResidentComplaints",
                column: "HostelMembershipId");

            migrationBuilder.CreateIndex(
                name: "IX_ResidentFeedbacks_HostelId",
                table: "ResidentFeedbacks",
                column: "HostelId");

            migrationBuilder.CreateIndex(
                name: "IX_ResidentFeedbacks_HostelMembershipId",
                table: "ResidentFeedbacks",
                column: "HostelMembershipId");

            migrationBuilder.CreateIndex(
                name: "IX_ResidentInvitations_BedId",
                table: "ResidentInvitations",
                column: "BedId");

            migrationBuilder.CreateIndex(
                name: "IX_ResidentInvitations_HostelId",
                table: "ResidentInvitations",
                column: "HostelId");

            migrationBuilder.CreateIndex(
                name: "IX_ResidentInvitations_RoomId",
                table: "ResidentInvitations",
                column: "RoomId");

            migrationBuilder.CreateIndex(
                name: "IX_ResidentInvitations_TokenHash",
                table: "ResidentInvitations",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ResidentProfiles_AccountCode",
                table: "ResidentProfiles",
                column: "AccountCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ResidentProfiles_UserId",
                table: "ResidentProfiles",
                column: "UserId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KeyDepositRecords");

            migrationBuilder.DropTable(
                name: "ResidentComplaints");

            migrationBuilder.DropTable(
                name: "ResidentFeedbacks");

            migrationBuilder.DropTable(
                name: "ResidentInvitations");

            migrationBuilder.DropTable(
                name: "ResidentProfiles");

            migrationBuilder.DropTable(
                name: "HostelMemberships");
        }
    }
}
