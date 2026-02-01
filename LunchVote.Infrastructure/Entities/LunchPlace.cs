using LunchVote.Infrastructure.Entities;

namespace LunchVote.Infrastructure.Entities;

public class LunchPlace
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? GooglePlaceId { get; set; }
    
    public string AddedByUserId { get; set; } = string.Empty;
    public User? AddedByUser { get; set; }
    
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
    public int TimesSuggested { get; set; }
    public int TimesWon { get; set; }
}
