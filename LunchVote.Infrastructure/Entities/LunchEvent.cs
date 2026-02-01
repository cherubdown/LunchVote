using LunchVote.Shared.Enums;

namespace LunchVote.Infrastructure.Entities;

public class LunchEvent
{
    public Guid Id { get; set; }
    public Guid FriendGroupId { get; set; }
    public FriendGroup? FriendGroup { get; set; }

    public DateOnly EventDate { get; set; }
    public EventStatus Status { get; set; } = EventStatus.Open;

    public Guid? WinnerLunchPlaceId { get; set; }
    public LunchPlace? WinnerLunchPlace { get; set; }

    public DateTime? ClosedAt { get; set; }

    // Navigation properties
    public ICollection<Suggestion> Suggestions { get; set; } = new List<Suggestion>();
    public ICollection<Rating> Ratings { get; set; } = new List<Rating>();
}
