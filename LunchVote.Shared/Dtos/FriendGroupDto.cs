using LunchVote.Shared.Enums;

namespace LunchVote.Shared.Dtos;

public class FriendGroupDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CreatorId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; }
    public string? InviteToken { get; set; } // Only visible if authorized
    public GroupRole? CurrentUserRole { get; set; }
}

public class CreateGroupDto
{
    public string Name { get; set; } = string.Empty;
}
