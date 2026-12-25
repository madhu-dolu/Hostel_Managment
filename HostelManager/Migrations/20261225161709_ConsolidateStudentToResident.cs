using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HostelManager.Migrations
{
    /// <inheritdoc />
    public partial class ConsolidateStudentToResident : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Add HostelMembershipId to Payments first (nullable during backfill).
            migrationBuilder.AddColumn<int>(
                name: "HostelMembershipId",
                table: "Payments",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_HostelMembershipId",
                table: "Payments",
                column: "HostelMembershipId");

            migrationBuilder.AddForeignKey(
                name: "FK_Payments_HostelMemberships_HostelMembershipId",
                table: "Payments",
                column: "HostelMembershipId",
                principalTable: "HostelMemberships",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // 2. Rename ReminderLogs.StudentId -> HostelMembershipId (index + FK added after data backfill).
            migrationBuilder.RenameColumn(
                name: "StudentId",
                table: "ReminderLogs",
                newName: "HostelMembershipId");

            // 3. Consolidate roles, ResidentProfiles, HostelMemberships, Payments, and ReminderLogs without losing data.
            migrationBuilder.Sql(@"
-- Ensure Resident role exists.
IF NOT EXISTS (SELECT 1 FROM AspNetRoles WHERE NormalizedName = 'RESIDENT')
BEGIN
    INSERT INTO AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
    VALUES (CAST(NEWID() AS NVARCHAR(450)), 'Resident', 'RESIDENT', CAST(NEWID() AS NVARCHAR(MAX)));
END;

DECLARE @ResidentRoleId NVARCHAR(450) = (SELECT TOP 1 Id FROM AspNetRoles WHERE NormalizedName = 'RESIDENT');
DECLARE @StudentRoleId NVARCHAR(450) = (SELECT TOP 1 Id FROM AspNetRoles WHERE NormalizedName = 'STUDENT');

-- Migrate all users in Student role to Resident role without duplicates or password/UserId changes.
IF @StudentRoleId IS NOT NULL AND @ResidentRoleId IS NOT NULL
BEGIN
    INSERT INTO AspNetUserRoles (UserId, RoleId)
    SELECT ur.UserId, @ResidentRoleId
    FROM AspNetUserRoles ur
    WHERE ur.RoleId = @StudentRoleId
      AND NOT EXISTS (
          SELECT 1 FROM AspNetUserRoles existing
          WHERE existing.UserId = ur.UserId AND existing.RoleId = @ResidentRoleId
      );

    DELETE FROM AspNetUserRoles WHERE RoleId = @StudentRoleId;
END;

-- Backfill ResidentProfiles for any legacy Students row with a UserId.
INSERT INTO ResidentProfiles (UserId, FullName, Email, PhoneNumber, IsEmailVerified, IsPhoneVerified, AccountCode, CreatedAt, UpdatedAt)
SELECT
    s.UserId,
    s.Name,
    s.Email,
    s.Phone,
    0,
    0,
    'BMB-' + RIGHT('000000' + CAST(s.Id AS VARCHAR(10)), 6),
    SYSUTCDATETIME(),
    SYSUTCDATETIME()
FROM Students s
WHERE s.UserId IS NOT NULL
  AND s.UserId <> ''
  AND NOT EXISTS (SELECT 1 FROM ResidentProfiles rp WHERE rp.UserId = s.UserId)
  AND NOT EXISTS (SELECT 1 FROM ResidentProfiles rp2 WHERE rp2.AccountCode = 'BMB-' + RIGHT('000000' + CAST(s.Id AS VARCHAR(10)), 6));

-- Backfill HostelMemberships for any legacy Students row not yet linked.
INSERT INTO HostelMemberships (UserId, LegacyStudentId, HostelId, RoomId, BedId, JoiningDate, VacatingDate, NextDueDate, Status, MonthlyFee, CreatedAt, UpdatedAt)
SELECT
    s.UserId,
    s.Id,
    s.HostelId,
    COALESCE(b.RoomId, (SELECT TOP 1 r.Id FROM Rooms r WHERE r.HostelId = s.HostelId ORDER BY r.Id)),
    s.BedId,
    s.JoinDate,
    CASE WHEN s.IsActive = 1 THEN NULL ELSE CAST(GETDATE() AS DATE) END,
    s.NextDueDate,
    CASE WHEN s.IsActive = 1 THEN 0 ELSE 1 END,
    s.MonthlyFee,
    SYSUTCDATETIME(),
    SYSUTCDATETIME()
FROM Students s
LEFT JOIN Beds b ON b.Id = s.BedId
WHERE s.UserId IS NOT NULL
  AND s.UserId <> ''
  AND NOT EXISTS (SELECT 1 FROM HostelMemberships hm WHERE hm.LegacyStudentId = s.Id)
  AND COALESCE(b.RoomId, (SELECT TOP 1 r.Id FROM Rooms r WHERE r.HostelId = s.HostelId ORDER BY r.Id)) IS NOT NULL;

-- Backfill Payments.HostelMembershipId from HostelMemberships.
UPDATE p
SET p.HostelMembershipId = hm.Id
FROM Payments p
INNER JOIN HostelMemberships hm ON hm.LegacyStudentId = p.StudentId
WHERE p.HostelMembershipId IS NULL AND p.StudentId IS NOT NULL;

-- Convert ReminderLogs.HostelMembershipId (which held legacy StudentId) to actual HostelMemberships.Id.
UPDATE rl
SET rl.HostelMembershipId = hm.Id
FROM ReminderLogs rl
LEFT JOIN HostelMemberships hm ON hm.LegacyStudentId = rl.HostelMembershipId
WHERE rl.HostelMembershipId IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM HostelMemberships existing WHERE existing.Id = rl.HostelMembershipId);
");

            // 4. Now add index + FK on ReminderLogs.HostelMembershipId.
            migrationBuilder.CreateIndex(
                name: "IX_ReminderLogs_HostelMembershipId",
                table: "ReminderLogs",
                column: "HostelMembershipId");

            migrationBuilder.AddForeignKey(
                name: "FK_ReminderLogs_HostelMemberships_HostelMembershipId",
                table: "ReminderLogs",
                column: "HostelMembershipId",
                principalTable: "HostelMemberships",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // 5. Remove legacy Student FK columns after backfill and archive Students table as LegacyResidents (no data dropped).
            migrationBuilder.DropForeignKey(
                name: "FK_HostelMemberships_Students_LegacyStudentId",
                table: "HostelMemberships");

            migrationBuilder.DropForeignKey(
                name: "FK_Payments_Students_StudentId",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_Payments_StudentId",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_HostelMemberships_LegacyStudentId",
                table: "HostelMemberships");

            migrationBuilder.DropColumn(
                name: "StudentId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "LegacyStudentId",
                table: "HostelMemberships");

            migrationBuilder.RenameTable(
                name: "Students",
                newName: "LegacyResidents");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(
                name: "LegacyResidents",
                newName: "Students");

            migrationBuilder.DropForeignKey(
                name: "FK_Payments_HostelMemberships_HostelMembershipId",
                table: "Payments");

            migrationBuilder.DropForeignKey(
                name: "FK_ReminderLogs_HostelMemberships_HostelMembershipId",
                table: "ReminderLogs");

            migrationBuilder.DropIndex(
                name: "IX_ReminderLogs_HostelMembershipId",
                table: "ReminderLogs");

            migrationBuilder.DropIndex(
                name: "IX_Payments_HostelMembershipId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "HostelMembershipId",
                table: "Payments");

            migrationBuilder.RenameColumn(
                name: "HostelMembershipId",
                table: "ReminderLogs",
                newName: "StudentId");

            migrationBuilder.AddColumn<int>(
                name: "StudentId",
                table: "Payments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "LegacyStudentId",
                table: "HostelMemberships",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_StudentId",
                table: "Payments",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelMemberships_LegacyStudentId",
                table: "HostelMemberships",
                column: "LegacyStudentId");

            migrationBuilder.AddForeignKey(
                name: "FK_HostelMemberships_Students_LegacyStudentId",
                table: "HostelMemberships",
                column: "LegacyStudentId",
                principalTable: "Students",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Payments_Students_StudentId",
                table: "Payments",
                column: "StudentId",
                principalTable: "Students",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
