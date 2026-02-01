namespace LunchVote.Shared.Dtos;

public class LunchPlaceDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string AddedByUserId { get; set; } = string.Empty;
    public int TimesSuggested { get; set; }
    public int TimesWon { get; set; }
}

public class CreateLunchPlaceDto
{
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
}
