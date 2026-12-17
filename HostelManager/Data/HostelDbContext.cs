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

    // Represents the Hostels table in the database.
    public DbSet<Hostel> Hostels { get; set; }

    // Represents the Rooms and Beds tables in the database.
    public DbSet<Room> Rooms { get; set; }
    public DbSet<Bed> Beds { get; set; }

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
    }
}
