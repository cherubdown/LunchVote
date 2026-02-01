using LunchVote.Infrastructure.Entities;

namespace LunchVote.Infrastructure.Entities;

public class Vote
{
    public Guid Id { get; set; }
    
    // De-normalized for unique constraint (One vote per user per event)
    public Guid LunchEventId { get; set; }
    public LunchEvent? LunchEvent { get; set; }

    public Guid SuggestionId { get; set; }
    public Suggestion? Suggestion { get; set; }

    public string UserId { get; set; } = string.Empty;
    public User? User { get; set; }

    public DateTime VotedAt { get; set; } = DateTime.UtcNow;
}
