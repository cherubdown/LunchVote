using Microsoft.AspNetCore.Identity;

namespace LunchVote.Infrastructure.Entities;

public class User : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ICollection<FriendGroupMember> GroupMemberships { get; set; } = new List<FriendGroupMember>();
}
