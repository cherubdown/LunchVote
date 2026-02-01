using System.Security.Claims;
using LunchVote.Infrastructure.Data;
using LunchVote.Infrastructure.Entities;
using LunchVote.Shared.Dtos;
using LunchVote.Shared.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LunchVote.Api.Controllers;

[ApiController]
[Route("api/groups/{groupId}")]
[Authorize]
public class EventsController : ControllerBase
{
    private readonly LunchVoteDbContext _context;

    public EventsController(LunchVoteDbContext context)
    {
        _context = context;
    }

    // Helper to check membership
    private async Task<bool> IsMember(Guid groupId, string userId)
    {
        return await _context.FriendGroupMembers.AnyAsync(m => m.FriendGroupId == groupId && m.UserId == userId);
    }

    [HttpGet("event/today")]
    public async Task<ActionResult<LunchEventDto>> GetTodayEvent(Guid groupId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();
        if (!await IsMember(groupId, userId)) return Forbid();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        
        var lunchEvent = await _context.LunchEvents
            .Include(e => e.WinnerLunchPlace)
            .Include(e => e.Suggestions)
                .ThenInclude(s => s.LunchPlace)
            .Include(e => e.Suggestions)
                .ThenInclude(s => s.Votes)
            .Include(e => e.Suggestions)
                .ThenInclude(s => s.SuggestedByUser)
            .FirstOrDefaultAsync(e => e.FriendGroupId == groupId && e.EventDate == today);

        if (lunchEvent == null)
        {
            // Auto-create event
            lunchEvent = new LunchEvent
            {
                Id = Guid.NewGuid(),
                FriendGroupId = groupId,
                EventDate = today,
                Status = EventStatus.Open
            };
            _context.LunchEvents.Add(lunchEvent);
            await _context.SaveChangesAsync();
        }

        var dto = new LunchEventDto
        {
            Id = lunchEvent.Id,
            FriendGroupId = lunchEvent.FriendGroupId,
            EventDate = lunchEvent.EventDate,
            Status = lunchEvent.Status,
            WinnerLunchPlaceId = lunchEvent.WinnerLunchPlaceId,
            WinnerLunchPlace = lunchEvent.WinnerLunchPlace != null ? MapPlace(lunchEvent.WinnerLunchPlace) : null,
            Suggestions = lunchEvent.Suggestions.Select(s => new SuggestionDto
            {
                Id = s.Id,
                LunchEventId = s.LunchEventId,
                LunchPlaceId = s.LunchPlaceId,
                LunchPlace = s.LunchPlace != null ? MapPlace(s.LunchPlace) : null,
                SuggestedByUserId = s.SuggestedByUserId,
                SuggestedByUserName = s.SuggestedByUser?.DisplayName,
                VoteCount = s.Votes.Count,
                CurrentUserVoted = s.Votes.Any(v => v.UserId == userId)
            }).ToList()
        };

        return Ok(dto);
    }

    private static LunchPlaceDto MapPlace(LunchPlace p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        Address = p.Address,
        AddedByUserId = p.AddedByUserId,
        TimesSuggested = p.TimesSuggested,
        TimesWon = p.TimesWon
    };

    [HttpPost("suggest")]
    public async Task<IActionResult> SuggestPlace(Guid groupId, CreateSuggestionDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();
        if (!await IsMember(groupId, userId)) return Forbid();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var lunchEvent = await _context.LunchEvents
            .FirstOrDefaultAsync(e => e.FriendGroupId == groupId && e.EventDate == today && e.Status == EventStatus.Open);

        if (lunchEvent == null) return BadRequest("No open event for today.");

        LunchPlace? place = null;
        if (dto.ExistingLunchPlaceId.HasValue)
        {
            place = await _context.LunchPlaces.FindAsync(dto.ExistingLunchPlaceId.Value);
            if (place == null) return NotFound("Lunch place not found.");
        }
        else if (!string.IsNullOrWhiteSpace(dto.NewLunchPlaceName))
        {
            place = new LunchPlace
            {
                Id = Guid.NewGuid(),
                Name = dto.NewLunchPlaceName,
                AddedByUserId = userId,
                AddedAt = DateTime.UtcNow
            };
            _context.LunchPlaces.Add(place);
        }
        else
        {
            return BadRequest("Must provide existing ID or new name.");
        }

        // Check availability of place object if added
        if (place == null) return BadRequest(); // Should not hit

        // Add suggestion
        var suggestion = new Suggestion
        {
            Id = Guid.NewGuid(),
            LunchEventId = lunchEvent.Id,
            LunchPlaceId = place.Id,
            SuggestedByUserId = userId,
            SuggestedAt = DateTime.UtcNow
        };
        
        place.TimesSuggested++; // Update stats
        _context.Suggestions.Add(suggestion);
        
        await _context.SaveChangesAsync();
        return Ok();
    }

    [HttpPost("vote/{suggestionId}")]
    public async Task<IActionResult> Vote(Guid groupId, Guid suggestionId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();
        if (!await IsMember(groupId, userId)) return Forbid();

        var suggestion = await _context.Suggestions
            .Include(s => s.LunchEvent)
            .FirstOrDefaultAsync(s => s.Id == suggestionId);

        if (suggestion == null) return NotFound();
        if (suggestion.LunchEvent!.FriendGroupId != groupId) return BadRequest("Suggestion not in this group.");
        if (suggestion.LunchEvent.Status != EventStatus.Open) return BadRequest("Voting is closed.");

        // Check if user already voted in this event
        var existingVote = await _context.Votes
            .FirstOrDefaultAsync(v => v.LunchEventId == suggestion.LunchEventId && v.UserId == userId);

        if (existingVote != null)
        {
            return BadRequest("User already voted in this event.");
        }

        var vote = new Vote
        {
            Id = Guid.NewGuid(),
            SuggestionId = suggestionId,
            LunchEventId = suggestion.LunchEventId,
            UserId = userId,
            VotedAt = DateTime.UtcNow
        };

        _context.Votes.Add(vote);
        await _context.SaveChangesAsync();
        return Ok();
    }

    [HttpPost("event/close")]
    public async Task<IActionResult> CloseEvent(Guid groupId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();
        
        // Check role (Owner/Admin)
        var member = await _context.FriendGroupMembers
            .FirstOrDefaultAsync(m => m.FriendGroupId == groupId && m.UserId == userId);
            
        if (member == null || (member.Role != GroupRole.Owner && member.Role != GroupRole.Admin))
            return Forbid();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var lunchEvent = await _context.LunchEvents
            .Include(e => e.Suggestions)
                .ThenInclude(s => s.Votes)
            .FirstOrDefaultAsync(e => e.FriendGroupId == groupId && e.EventDate == today && e.Status == EventStatus.Open);

        if (lunchEvent == null) return BadRequest("No open event for today.");

        // Tally votes
        var winnerSuggestion = lunchEvent.Suggestions
            .OrderByDescending(s => s.Votes.Count)
            .ThenBy(s => Guid.NewGuid()) // Random tiebreaker
            .FirstOrDefault();

        lunchEvent.Status = EventStatus.VotingClosed;
        lunchEvent.ClosedAt = DateTime.UtcNow;
        
        if (winnerSuggestion != null)
        {
            lunchEvent.WinnerLunchPlaceId = winnerSuggestion.LunchPlaceId;
            // Update stats
             var place = await _context.LunchPlaces.FindAsync(winnerSuggestion.LunchPlaceId);
             if (place != null) place.TimesWon++;
        }

        await _context.SaveChangesAsync();
        return Ok();
    }

    [HttpPost("event/complete")]
    public async Task<IActionResult> CompleteEvent(Guid groupId)
    {
         var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();
        
        var member = await _context.FriendGroupMembers
            .FirstOrDefaultAsync(m => m.FriendGroupId == groupId && m.UserId == userId);
            
        if (member == null || (member.Role != GroupRole.Owner && member.Role != GroupRole.Admin))
            return Forbid();

        var today = DateOnly.FromDateTime(DateTime.UtcNow); // Or find the relevant event
        // The spec implies we mark the event "Completed" to enable ratings. This might be "today's" event or a specific one.
        // Assuming today's logic for simplicity, or we could pass eventId.
        // I'll stick to 'active' event logic or look for VotingClosed event.
        var lunchEvent = await _context.LunchEvents
            .FirstOrDefaultAsync(e => e.FriendGroupId == groupId && e.EventDate == today && e.Status == EventStatus.VotingClosed);
            
        if (lunchEvent == null) return BadRequest("No event ready to complete.");

        lunchEvent.Status = EventStatus.Completed;
        await _context.SaveChangesAsync();
        return Ok();
    }
    
    [HttpPost("rate")]
    public async Task<IActionResult> RateEvent(Guid groupId, CreateRatingDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();
        if (!await IsMember(groupId, userId)) return Forbid();

        // Rate the LAST completed event? Spec: "For completed LunchEvents... Each member can leave a rating".
        // Probably need to specify EventId or assume most recent completed. 
        // Spec 6. API: POST /api/groups/{groupId}/rate
        // It doesn't take eventId in route.
        // I will assume it rates the *today's* completed event or the last one.
        // Let's look for a completed event today.
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var lunchEvent = await _context.LunchEvents
            .FirstOrDefaultAsync(e => e.FriendGroupId == groupId && e.EventDate == today && e.Status == EventStatus.Completed);
            
        if (lunchEvent == null) return BadRequest("No completed event found for today.");

        var existingRating = await _context.Ratings
            .FirstOrDefaultAsync(r => r.LunchEventId == lunchEvent.Id && r.UserId == userId);

        if (existingRating != null) return BadRequest("Already rated.");

        var rating = new Rating
        {
            Id = Guid.NewGuid(),
            LunchEventId = lunchEvent.Id,
            UserId = userId,
            Stars = dto.Stars,
            Comment = dto.Comment,
            RatedAt = DateTime.UtcNow
        };

        _context.Ratings.Add(rating);
        await _context.SaveChangesAsync();
        return Ok();
    }
}
