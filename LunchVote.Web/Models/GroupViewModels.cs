using LunchVote.Shared.Dtos;

namespace LunchVote.Web.Models;

public class GroupDashboardViewModel
{
    public FriendGroupDto Group { get; set; } = new();
    public LunchEventDto? ActiveEvent { get; set; }
    // Helpers for UI state
    public bool CanSuggest { get; set; }
    public bool CanVote { get; set; }
    public bool ShowWinner { get; set; }
}

public class CreateGroupViewModel
{
    public string Name { get; set; } = string.Empty;
}
