namespace LunchVote.Shared.Dtos;

public class VoteDto
{
    public Guid Id { get; set; }
    public Guid SuggestionId { get; set; }
    public string UserId { get; set; } = string.Empty;
}
