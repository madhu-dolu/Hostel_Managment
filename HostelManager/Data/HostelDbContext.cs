using HostelManager.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HostelManager.Data;

// Connects our C# models and Identity login tables to SQL Server.
public class HostelDbContext : IdentityDbContext<IdentityUser>
{
    public HostelDbContext(DbContextOptions<HostelDbContext> options) : base(options)
    {
    }

    // Represents the OwnerProfiles table in the database.
    public DbSet<OwnerProfile> OwnerProfiles { get; set; }

    // Represents the Hostels and HostelImages tables in the database.
    public DbSet<Hostel> Hostels { get; set; }
    public DbSet<HostelImage> HostelImages { get; set; }

    // Represents the Rooms, RoomImages, and Beds tables in the database.
    public DbSet<Room> Rooms { get; set; }
    public DbSet<RoomImage> RoomImages { get; set; }
    public DbSet<Bed> Beds { get; set; }
    public DbSet<Payment> Payments { get; set; }
    public DbSet<ReminderLog> ReminderLogs { get; set; }

    // Unified Resident Account, Membership, Key Deposit, Invitations, Complaints & Feedback.
    public DbSet<ResidentProfile> ResidentProfiles { get; set; }
    public DbSet<HostelMembership> HostelMemberships { get; set; }
    public DbSet<KeyDepositRecord> KeyDepositRecords { get; set; }
    public DbSet<ResidentInvitation> ResidentInvitations { get; set; }
    public DbSet<Complaint> Complaints { get; set; }
    public DbSet<Feedback> Feedbacks { get; set; }
    public DbSet<ResidentEmailOtp> ResidentEmailOtps { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Always call base first so Identity configures AspNetUsers, AspNetRoles, etc.
        base.OnModelCreating(builder);

        // Each owner login can have only one OwnerProfile row.
        builder.Entity<OwnerProfile>()
            .HasIndex(o => o.UserId)
            .IsUnique();

        // Link OwnerProfile.UserId to AspNetUsers.Id and prevent accidental cascade deletes.
        builder.Entity<OwnerProfile>()
            .HasOne<IdentityUser>()
            .WithOne()
            .HasForeignKey<OwnerProfile>(o => o.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Hostel names must be unique per owner (BR23), not across the whole system.
        builder.Entity<Hostel>()
            .HasIndex(h => new { h.OwnerId, h.Name })
            .IsUnique();

        // Every hostel belongs to one owner in AspNetUsers, with Restrict delete.
        builder.Entity<Hostel>()
            .HasOne<IdentityUser>()
            .WithMany()
            .HasForeignKey(h => h.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        // One Hostel has many HostelImages; Cascade deletes photo rows when a hostel is deleted (BR37 exception).
        builder.Entity<HostelImage>()
            .HasOne(hi => hi.Hostel)
            .WithMany(h => h.Images)
            .HasForeignKey(hi => hi.HostelId)
            .OnDelete(DeleteBehavior.Cascade);

        // Room numbers must be unique inside one hostel.
        builder.Entity<Room>()
            .HasIndex(r => new { r.HostelId, r.RoomNumber })
            .IsUnique();

        // One Hostel has many Rooms; prevent deleting a hostel that still has rooms.
        builder.Entity<Room>()
            .HasOne(r => r.Hostel)
            .WithMany(h => h.Rooms)
            .HasForeignKey(r => r.HostelId)
            .OnDelete(DeleteBehavior.Restrict);

        // One Room has many extra RoomImages; use Restrict so RoomController deletes images explicitly.
        builder.Entity<RoomImage>()
            .HasOne(ri => ri.Room)
            .WithMany(r => r.RoomImages)
            .HasForeignKey(ri => ri.RoomId)
            .OnDelete(DeleteBehavior.Restrict);

        // Bed numbers must be unique inside one room.
        builder.Entity<Bed>()
            .HasIndex(b => new { b.RoomId, b.BedNumber })
            .IsUnique();

        // One Room has many Beds; prevent deleting a room that still has beds.
        builder.Entity<Bed>()
            .HasOne(b => b.Room)
            .WithMany(r => r.Beds)
            .HasForeignKey(b => b.RoomId)
            .OnDelete(DeleteBehavior.Restrict);

        // Payment -> HostelMembership (Restrict delete so stay payment history is preserved, BR15).
        builder.Entity<Payment>()
            .HasOne(p => p.HostelMembership)
            .WithMany()
            .HasForeignKey(p => p.HostelMembershipId)
            .OnDelete(DeleteBehavior.Restrict);

        // ReminderLog -> HostelMembership (Restrict delete).
        builder.Entity<ReminderLog>()
            .HasOne(r => r.HostelMembership)
            .WithMany()
            .HasForeignKey(r => r.HostelMembershipId)
            .OnDelete(DeleteBehavior.Restrict);

        // ResidentProfile: one profile per permanent Identity user and unique AccountCode.
        builder.Entity<ResidentProfile>()
            .HasIndex(rp => rp.UserId)
            .IsUnique();

        builder.Entity<ResidentProfile>()
            .HasIndex(rp => rp.AccountCode)
            .IsUnique();

        builder.Entity<ResidentProfile>()
            .HasOne<IdentityUser>()
            .WithOne()
            .HasForeignKey<ResidentProfile>(rp => rp.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // HostelMembership: preserves stay history; Restrict on all FKs.
        builder.Entity<HostelMembership>()
            .HasIndex(m => new { m.UserId, m.Status });

        builder.Entity<HostelMembership>()
            .HasOne(m => m.Hostel)
            .WithMany()
            .HasForeignKey(m => m.HostelId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<HostelMembership>()
            .HasOne(m => m.Room)
            .WithMany()
            .HasForeignKey(m => m.RoomId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<HostelMembership>()
            .HasOne(m => m.Bed)
            .WithMany()
            .HasForeignKey(m => m.BedId)
            .OnDelete(DeleteBehavior.Restrict);

        // KeyDepositRecord: 1:1 with HostelMembership, Restrict delete.
        builder.Entity<KeyDepositRecord>()
            .HasIndex(k => k.HostelMembershipId)
            .IsUnique();

        builder.Entity<KeyDepositRecord>()
            .HasOne(k => k.HostelMembership)
            .WithOne(m => m.KeyDeposit)
            .HasForeignKey<KeyDepositRecord>(k => k.HostelMembershipId)
            .OnDelete(DeleteBehavior.Restrict);

        // ResidentInvitation: unique TokenHash, Restrict delete on Hostel/Room/Bed.
        builder.Entity<ResidentInvitation>()
            .HasIndex(i => i.TokenHash)
            .IsUnique();

        builder.Entity<ResidentInvitation>()
            .HasOne(i => i.Hostel)
            .WithMany()
            .HasForeignKey(i => i.HostelId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ResidentInvitation>()
            .HasOne(i => i.Room)
            .WithMany()
            .HasForeignKey(i => i.RoomId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ResidentInvitation>()
            .HasOne(i => i.Bed)
            .WithMany()
            .HasForeignKey(i => i.BedId)
            .OnDelete(DeleteBehavior.Restrict);

        // Complaint & Feedback: mapped to ResidentComplaints / ResidentFeedbacks with Restrict delete.
        builder.Entity<Complaint>()
            .ToTable("ResidentComplaints")
            .HasOne(c => c.Hostel)
            .WithMany()
            .HasForeignKey(c => c.HostelId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Complaint>()
            .HasOne(c => c.HostelMembership)
            .WithMany()
            .HasForeignKey(c => c.HostelMembershipId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Feedback>()
            .ToTable("ResidentFeedbacks")
            .HasOne(f => f.Hostel)
            .WithMany()
            .HasForeignKey(f => f.HostelId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Feedback>()
            .HasOne(f => f.HostelMembership)
            .WithMany()
            .HasForeignKey(f => f.HostelMembershipId)
            .OnDelete(DeleteBehavior.Restrict);

        // ResidentEmailOtp: short-lived, single-use 6-digit email OTPs for Resident login.
        builder.Entity<ResidentEmailOtp>()
            .HasIndex(o => new { o.Email, o.CreatedAtUtc });

        builder.Entity<ResidentEmailOtp>()
            .HasIndex(o => new { o.UserId, o.IsInvalidated, o.ConsumedAtUtc, o.ExpiresAtUtc });

        builder.Entity<ResidentEmailOtp>()
            .HasOne<IdentityUser>()
            .WithMany()
            .HasForeignKey(o => o.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
