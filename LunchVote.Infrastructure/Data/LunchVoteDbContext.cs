using LunchVote.Infrastructure.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LunchVote.Infrastructure.Data;

public class LunchVoteDbContext : IdentityDbContext<User>
{
    public LunchVoteDbContext(DbContextOptions<LunchVoteDbContext> options) : base(options)
    {
    }

    public DbSet<FriendGroup> FriendGroups { get; set; }
    public DbSet<FriendGroupMember> FriendGroupMembers { get; set; }
    public DbSet<LunchPlace> LunchPlaces { get; set; }
    public DbSet<LunchEvent> LunchEvents { get; set; }
    public DbSet<Suggestion> Suggestions { get; set; }
    public DbSet<Vote> Votes { get; set; }
    public DbSet<Rating> Ratings { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // FriendGroup
        builder.Entity<FriendGroup>()
            .HasIndex(g => g.InviteToken)
            .IsUnique();

        builder.Entity<FriendGroup>()
            .HasOne(g => g.Creator)
            .WithMany()
            .HasForeignKey(g => g.CreatorId)
            .OnDelete(DeleteBehavior.Restrict);

        // FriendGroupMember (Many-to-Many)
        builder.Entity<FriendGroupMember>()
            .HasKey(m => new { m.FriendGroupId, m.UserId });

        builder.Entity<FriendGroupMember>()
            .HasOne(m => m.FriendGroup)
            .WithMany(g => g.Members)
            .HasForeignKey(m => m.FriendGroupId);

        builder.Entity<FriendGroupMember>()
            .HasOne(m => m.User)
            .WithMany(u => u.GroupMemberships)
            .HasForeignKey(m => m.UserId);

        // LunchEvent
        builder.Entity<LunchEvent>()
            .HasOne(e => e.WinnerLunchPlace)
            .WithMany()
            .HasForeignKey(e => e.WinnerLunchPlaceId)
            .OnDelete(DeleteBehavior.SetNull);

        // Suggestion
        builder.Entity<Suggestion>()
            .HasOne(s => s.LunchEvent)
            .WithMany(e => e.Suggestions)
            .HasForeignKey(s => s.LunchEventId);
            
        builder.Entity<Suggestion>()
            .HasOne(s => s.LunchPlace)
            .WithMany()
            .HasForeignKey(s => s.LunchPlaceId);

        // Vote
        builder.Entity<Vote>()
            .HasOne(v => v.LunchEvent)
            .WithMany() 
            .HasForeignKey(v => v.LunchEventId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Vote>()
            .HasIndex(v => new { v.LunchEventId, v.UserId })
            .IsUnique();
        
        // Rating
        builder.Entity<Rating>()
            .HasIndex(r => new { r.LunchEventId, r.UserId })
            .IsUnique();
    }
}
