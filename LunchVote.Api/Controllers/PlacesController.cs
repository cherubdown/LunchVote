using LunchVote.Infrastructure.Data;
using LunchVote.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LunchVote.Api.Controllers;

[ApiController]
[Route("api/places")]
[Authorize]
public class PlacesController : ControllerBase
{
    private readonly LunchVoteDbContext _context;

    public PlacesController(LunchVoteDbContext context)
    {
        _context = context;
    }

    [HttpGet("popular")]
    public async Task<ActionResult<List<LunchPlaceDto>>> GetPopularPlaces()
    {
        var places = await _context.LunchPlaces
            .OrderByDescending(p => p.TimesWon)
            .ThenByDescending(p => p.TimesSuggested)
            .Take(20)
            .Select(p => new LunchPlaceDto
            {
                Id = p.Id,
                Name = p.Name,
                Address = p.Address,
                AddedByUserId = p.AddedByUserId,
                TimesSuggested = p.TimesSuggested,
                TimesWon = p.TimesWon
            })
            .ToListAsync();

        return Ok(places);
    }
}
