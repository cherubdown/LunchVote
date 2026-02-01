using LunchVote.Shared.Enums;

namespace LunchVote.Infrastructure.Entities;

public class FriendGroupMember
{
    public Guid FriendGroupId { get; set; }
    public FriendGroup? FriendGroup { get; set; }

    public string UserId { get; set; } = string.Empty;
    public User? User { get; set; }

    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    public GroupRole Role { get; set; }
}
