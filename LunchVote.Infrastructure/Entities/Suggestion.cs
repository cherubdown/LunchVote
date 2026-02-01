namespace LunchVote.Infrastructure.Entities;

public class Suggestion
{
    public Guid Id { get; set; }
    
    public Guid LunchEventId { get; set; }
    public LunchEvent? LunchEvent { get; set; }

    public Guid LunchPlaceId { get; set; }
    public LunchPlace? LunchPlace { get; set; }

    public string SuggestedByUserId { get; set; } = string.Empty;
    public User? SuggestedByUser { get; set; }

    public DateTime SuggestedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public ICollection<Vote> Votes { get; set; } = new List<Vote>();
}
