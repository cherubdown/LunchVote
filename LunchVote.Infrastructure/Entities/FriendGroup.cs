using LunchVote.Infrastructure.Entities;

namespace LunchVote.Infrastructure.Entities;

public class FriendGroup
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CreatorId { get; set; } = string.Empty;
    public User? Creator { get; set; }
    public string InviteToken { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public ICollection<FriendGroupMember> Members { get; set; } = new List<FriendGroupMember>();
    public ICollection<LunchEvent> Events { get; set; } = new List<LunchEvent>();
}
