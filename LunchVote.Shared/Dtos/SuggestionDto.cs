namespace LunchVote.Shared.Dtos;

public class SuggestionDto
{
    public Guid Id { get; set; }
    public Guid LunchEventId { get; set; }
    public Guid LunchPlaceId { get; set; }
    public LunchPlaceDto? LunchPlace { get; set; }
    public string SuggestedByUserId { get; set; } = string.Empty;
    public string? SuggestedByUserName { get; set; }
    public int VoteCount { get; set; }
    public bool CurrentUserVoted { get; set; }
}

public class CreateSuggestionDto
{
    public Guid? ExistingLunchPlaceId { get; set; }
    public string? NewLunchPlaceName { get; set; } // If creating a new place
}
