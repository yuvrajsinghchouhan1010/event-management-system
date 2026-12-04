using EventManagement.Api.Data;
using EventManagement.Api.DTOs;
using EventManagement.Api.Extensions;
using EventManagement.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Api.Controllers;

[ApiController]
[Route("api/events")]
public class EventsController : ControllerBase
{
    private readonly AppDbContext _db;

    public EventsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<EventDto>>> GetPublishedEvents([FromQuery] string? category = null)
    {
        var query = _db.Events
            .AsNoTracking()
            .Include(e => e.Organiser)
            .Where(e => e.Status == EventStatuses.Published);

        if (!string.IsNullOrWhiteSpace(category))
        {
            var cat = category.Trim().ToLowerInvariant();
            query = query.Where(e => e.Category != null && e.Category.ToLower() == cat);
        }

        var events = await query
            .OrderBy(e => e.Date)
            .Select(e => ToDto(e))
            .ToListAsync();

        return Ok(events);
    }

    [HttpGet("manage")]
    [Authorize(Roles = $"{Roles.Organiser},{Roles.SuperAdmin}")]
    public async Task<ActionResult<IReadOnlyList<EventDto>>> GetManagedEvents()
    {
        var userId = User.GetUserId();
        var role = User.GetUserRole();

        var query = _db.Events
            .AsNoTracking()
            .Include(e => e.Organiser)
            .AsQueryable();

        if (!string.Equals(role, Roles.SuperAdmin, StringComparison.Ordinal))
        {
            query = query.Where(e => e.OrganiserId == userId);
        }

        var events = await query
            .OrderBy(e => e.Date)
            .Select(e => ToDto(e))
            .ToListAsync();

        return Ok(events);
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<EventDto>> GetEventById(Guid id)
    {
        var ev = await _db.Events
            .AsNoTracking()
            .Include(e => e.Organiser)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (ev is null)
        {
            return NotFound(new { error = "Event not found." });
        }

        if (!string.Equals(ev.Status, EventStatuses.Published, StringComparison.Ordinal))
        {
            var isAuthenticated = User.Identity?.IsAuthenticated == true;
            if (!isAuthenticated)
            {
                return NotFound(new { error = "Event not found." });
            }

            var userId = User.GetUserId();
            var role = User.GetUserRole();
            if (!CanManageEvent(ev, userId, role))
            {
                return NotFound(new { error = "Event not found." });
            }
        }

        return Ok(ToDto(ev));
    }

    [HttpPost]
    [Authorize(Roles = $"{Roles.Organiser},{Roles.SuperAdmin}")]
    public async Task<ActionResult<EventDto>> CreateEvent([FromBody] CreateEventRequest request)
    {
        if (request.Date.ToUniversalTime() <= DateTime.UtcNow)
        {
            return BadRequest(new { error = "Event date must be in the future." });
        }

        var userId = User.GetUserId();
        var organiser = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (organiser is null)
        {
            return Unauthorized(new { error = "User account no longer exists." });
        }

        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Category = string.IsNullOrWhiteSpace(request.Category) ? null : request.Category.Trim(),
            Date = request.Date.ToUniversalTime(),
            Venue = request.Venue.Trim(),
            Capacity = request.Capacity,
            SeatsBooked = 0,
            Status = EventStatuses.Draft,
            OrganiserId = userId
        };

        _db.Events.Add(ev);
        await _db.SaveChangesAsync();

        ev.Organiser = organiser;
        return CreatedAtAction(nameof(GetEventById), new { id = ev.Id }, ToDto(ev));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = $"{Roles.Organiser},{Roles.SuperAdmin}")]
    public async Task<ActionResult<EventDto>> UpdateEvent(Guid id, [FromBody] UpdateEventRequest request)
    {
        var ev = await _db.Events
            .Include(e => e.Organiser)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (ev is null)
        {
            return NotFound(new { error = "Event not found." });
        }

        if (!CanManageEvent(ev, User.GetUserId(), User.GetUserRole()))
        {
            return Forbid();
        }

        if (request.Capacity < ev.SeatsBooked)
        {
            return BadRequest(new
            {
                error = $"Capacity cannot be less than currently booked seats ({ev.SeatsBooked})."
            });
        }

        ev.Title = request.Title.Trim();
        ev.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        ev.Category = string.IsNullOrWhiteSpace(request.Category) ? null : request.Category.Trim();
        ev.Date = request.Date.ToUniversalTime();
        ev.Venue = request.Venue.Trim();
        ev.Capacity = request.Capacity;

        await _db.SaveChangesAsync();
        return Ok(ToDto(ev));
    }

    [HttpPost("{id:guid}/publish")]
    [Authorize(Roles = $"{Roles.Organiser},{Roles.SuperAdmin}")]
    public async Task<ActionResult<EventDto>> PublishEvent(Guid id)
    {
        var ev = await _db.Events
            .Include(e => e.Organiser)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (ev is null)
        {
            return NotFound(new { error = "Event not found." });
        }

        if (!CanManageEvent(ev, User.GetUserId(), User.GetUserRole()))
        {
            return Forbid();
        }

        if (string.Equals(ev.Status, EventStatuses.Cancelled, StringComparison.Ordinal))
        {
            return BadRequest(new { error = "Cancelled events cannot be published." });
        }

        ev.Status = EventStatuses.Published;
        await _db.SaveChangesAsync();
        return Ok(ToDto(ev));
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = $"{Roles.Organiser},{Roles.SuperAdmin}")]
    public async Task<ActionResult<EventDto>> CancelEvent(Guid id)
    {
        var ev = await _db.Events
            .Include(e => e.Organiser)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (ev is null)
        {
            return NotFound(new { error = "Event not found." });
        }

        if (!CanManageEvent(ev, User.GetUserId(), User.GetUserRole()))
        {
            return Forbid();
        }

        ev.Status = EventStatuses.Cancelled;
        await _db.SaveChangesAsync();
        return Ok(ToDto(ev));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = $"{Roles.Organiser},{Roles.SuperAdmin}")]
    public async Task<IActionResult> DeleteEvent(Guid id)
    {
        var ev = await _db.Events.FirstOrDefaultAsync(e => e.Id == id);
        if (ev is null)
        {
            return NotFound(new { error = "Event not found." });
        }

        if (!CanManageEvent(ev, User.GetUserId(), User.GetUserRole()))
        {
            return Forbid();
        }

        var hasActiveBookings = await _db.Bookings
            .AnyAsync(b => b.EventId == id && b.Status == BookingStatuses.Active);

        if (hasActiveBookings)
        {
            return Conflict(new { error = "Cannot delete an event that has active bookings." });
        }

        _db.Events.Remove(ev);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static bool CanManageEvent(Event ev, Guid userId, string role) =>
        string.Equals(role, Roles.SuperAdmin, StringComparison.Ordinal) || ev.OrganiserId == userId;

    private static EventDto ToDto(Event e) =>
        new(
            e.Id,
            e.Title,
            e.Description,
            e.Category,
            e.Date,
            e.Venue,
            e.Capacity,
            e.SeatsBooked,
            Math.Max(0, e.Capacity - e.SeatsBooked),
            e.Status,
            e.OrganiserId,
            e.Organiser?.Name ?? string.Empty);
}
