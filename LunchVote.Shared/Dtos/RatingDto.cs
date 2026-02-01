namespace LunchVote.Shared.Dtos;

public class RatingDto
{
    public Guid Id { get; set; }
    public Guid LunchEventId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string? UserName { get; set; }
    public int Stars { get; set; }
    public string? Comment { get; set; }
}

public class CreateRatingDto
{
    public int Stars { get; set; }
    public string? Comment { get; set; }
}
