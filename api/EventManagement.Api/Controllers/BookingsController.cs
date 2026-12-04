using EventManagement.Api.Data;
using EventManagement.Api.DTOs;
using EventManagement.Api.Extensions;
using EventManagement.Api.Models;
using EventManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Api.Controllers;

[ApiController]
[Authorize]
public class BookingsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IBookingService _bookingService;

    public BookingsController(AppDbContext db, IBookingService bookingService)
    {
        _db = db;
        _bookingService = bookingService;
    }

    [HttpPost("api/events/{id:guid}/bookings")]
    [Authorize(Roles = Roles.Participant)]
    public async Task<ActionResult<BookingDto>> BookSeat(Guid id)
    {
        var result = await _bookingService.BookSeatAsync(
            id,
            User.GetUserId(),
            User.GetUserRole());

        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, new { error = result.Error });
        }

        return StatusCode(result.StatusCode, result.Data);
    }

    [HttpDelete("api/bookings/{id:guid}")]
    public async Task<ActionResult<BookingDto>> CancelBooking(Guid id)
    {
        var result = await _bookingService.CancelBookingAsync(
            id,
            User.GetUserId(),
            User.GetUserRole());

        if (!result.Succeeded)
        {
            if (result.StatusCode == 403)
            {
                return Forbid();
            }
            return StatusCode(result.StatusCode, new { error = result.Error });
        }

        return Ok(result.Data);
    }

    [HttpGet("api/me/bookings")]
    [Authorize(Roles = Roles.Participant)]
    public async Task<ActionResult<IReadOnlyList<BookingDto>>> GetMyBookings()
    {
        var userId = User.GetUserId();

        var bookings = await _db.Bookings
            .AsNoTracking()
            .Include(b => b.Event)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .Select(b => new BookingDto(
                b.Id,
                b.EventId,
                b.Event!.Title,
                b.Event.Date,
                b.Event.Venue,
                b.Event.Status,
                b.UserId,
                b.Status,
                b.CreatedAt,
                b.CancelledAt))
            .ToListAsync();

        return Ok(bookings);
    }

    [HttpGet("api/events/{id:guid}/bookings")]
    [Authorize(Roles = $"{Roles.Organiser},{Roles.SuperAdmin}")]
    public async Task<ActionResult<IReadOnlyList<EventParticipantBookingDto>>> GetEventBookings(Guid id)
    {
        var ev = await _db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (ev is null)
        {
            return NotFound(new { error = "Event not found." });
        }

        var userId = User.GetUserId();
        var role = User.GetUserRole();
        if (!string.Equals(role, Roles.SuperAdmin, StringComparison.Ordinal) && ev.OrganiserId != userId)
        {
            return Forbid();
        }

        var participants = await _db.Bookings
            .AsNoTracking()
            .Include(b => b.User)
            .Where(b => b.EventId == id)
            .OrderByDescending(b => b.CreatedAt)
            .Select(b => new EventParticipantBookingDto(
                b.Id,
                b.UserId,
                b.User!.Name,
                b.User.Email,
                b.Status,
                b.CreatedAt,
                b.CancelledAt))
            .ToListAsync();

        return Ok(participants);
    }
}
