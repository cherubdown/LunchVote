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
[Route("api/[controller]")]
[Authorize]
public class GroupsController : ControllerBase
{
    private readonly LunchVoteDbContext _context;

    public GroupsController(LunchVoteDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<List<FriendGroupDto>>> GetUserGroups()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var groups = await _context.FriendGroupMembers
            .Where(m => m.UserId == userId)
            .Include(m => m.FriendGroup)
            .Select(m => new FriendGroupDto
            {
                Id = m.FriendGroup!.Id,
                Name = m.FriendGroup.Name,
                CreatorId = m.FriendGroup.CreatorId,
                CreatedAt = m.FriendGroup.CreatedAt,
                IsActive = m.FriendGroup.IsActive,
                InviteToken = m.Role == GroupRole.Owner || m.Role == GroupRole.Admin ? m.FriendGroup.InviteToken : null,
                CurrentUserRole = m.Role
            })
            .ToListAsync();

        return Ok(groups);
    }

    [HttpPost]
    public async Task<ActionResult<FriendGroupDto>> CreateGroup(CreateGroupDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var group = new FriendGroup
        {
            Id = Guid.NewGuid(),
            Name = dto.Name,
            CreatorId = userId,
            InviteToken = Guid.NewGuid().ToString("N"), // Simple token
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        var membership = new FriendGroupMember
        {
            FriendGroupId = group.Id,
            UserId = userId,
            Role = GroupRole.Owner,
            JoinedAt = DateTime.UtcNow
        };

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            _context.FriendGroups.Add(group);
            _context.FriendGroupMembers.Add(membership);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        return CreatedAtAction(nameof(GetGroup), new { groupId = group.Id }, new FriendGroupDto
        {
            Id = group.Id,
            Name = group.Name,
            CreatorId = group.CreatorId,
            CreatedAt = group.CreatedAt,
            IsActive = group.IsActive,
            InviteToken = group.InviteToken,
            CurrentUserRole = GroupRole.Owner
        });
    }

    [HttpGet("{groupId}")]
    public async Task<ActionResult<FriendGroupDto>> GetGroup(Guid groupId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var member = await _context.FriendGroupMembers
            .Include(m => m.FriendGroup)
            .FirstOrDefaultAsync(m => m.FriendGroupId == groupId && m.UserId == userId);

        if (member == null || member.FriendGroup == null)
        {
            return NotFound();
        }

        var dto = new FriendGroupDto
        {
            Id = member.FriendGroup.Id,
            Name = member.FriendGroup.Name,
            CreatorId = member.FriendGroup.CreatorId,
            CreatedAt = member.FriendGroup.CreatedAt,
            IsActive = member.FriendGroup.IsActive,
            InviteToken = member.Role == GroupRole.Owner || member.Role == GroupRole.Admin ? member.FriendGroup.InviteToken : null,
            CurrentUserRole = member.Role
        };

        return Ok(dto);
    }
}
