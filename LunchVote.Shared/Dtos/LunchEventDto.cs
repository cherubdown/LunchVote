using LunchVote.Shared.Enums;

namespace LunchVote.Shared.Dtos;

public class LunchEventDto
{
    public Guid Id { get; set; }
    public Guid FriendGroupId { get; set; }
    public DateOnly EventDate { get; set; }
    public EventStatus Status { get; set; }
    public Guid? WinnerLunchPlaceId { get; set; }
    public LunchPlaceDto? WinnerLunchPlace { get; set; }
    public List<SuggestionDto> Suggestions { get; set; } = new();
}
