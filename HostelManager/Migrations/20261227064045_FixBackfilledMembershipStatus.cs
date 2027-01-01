using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HostelManager.Migrations
{
    /// <inheritdoc />
    public partial class FixBackfilledMembershipStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF OBJECT_ID(N'LegacyResidents', N'U') IS NOT NULL
BEGIN
    UPDATE hm
    SET hm.Status = CASE WHEN lr.IsActive = 1 THEN 1 ELSE 2 END
    FROM HostelMemberships hm
    INNER JOIN LegacyResidents lr
        ON lr.UserId = hm.UserId
       AND lr.HostelId = hm.HostelId
       AND lr.JoinDate = hm.JoiningDate
    WHERE (lr.IsActive = 1 AND hm.Status = 0)
       OR (lr.IsActive = 0 AND hm.Status = 1 AND hm.VacatingDate IS NOT NULL);
END;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // No destructive rollback needed.
        }
    }
}
