namespace LunchVote.Infrastructure.Entities;

public class Rating
{
    public Guid Id { get; set; }
    
    public Guid LunchEventId { get; set; }
    public LunchEvent? LunchEvent { get; set; }

    public string UserId { get; set; } = string.Empty;
    public User? User { get; set; }

    public int Stars { get; set; }
    public string? Comment { get; set; }
    
    public DateTime RatedAt { get; set; } = DateTime.UtcNow;
}
