using EventManagement.Api.Data;
using EventManagement.Api.DTOs;
using EventManagement.Api.Extensions;
using EventManagement.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = $"{Roles.Organiser},{Roles.SuperAdmin}")]
public class ReportsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ReportsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<ReportSummaryDto>> GetSummary()
    {
        var userId = User.GetUserId();
        var role = User.GetUserRole();
        var isAdmin = string.Equals(role, Roles.SuperAdmin, StringComparison.Ordinal);

        var eventsQuery = _db.Events.AsNoTracking();
        if (!isAdmin)
        {
            eventsQuery = eventsQuery.Where(e => e.OrganiserId == userId);
        }

        var eventRows = await eventsQuery
            .OrderBy(e => e.Date)
            .Select(e => new EventReportRowDto(
                e.Id,
                e.Title,
                e.Category,
                e.Date,
                e.Venue,
                e.Status,
                e.SeatsBooked,
                e.Capacity,
                Math.Max(0, e.Capacity - e.SeatsBooked)))
            .ToListAsync();

        var totalUsers = isAdmin
            ? await _db.Users.CountAsync()
            : await _db.Bookings
                .Where(b => b.Event!.OrganiserId == userId && b.Status == BookingStatuses.Active)
                .Select(b => b.UserId)
                .Distinct()
                .CountAsync();

        var totalActiveBookings = eventRows.Sum(e => e.SeatsBooked);

        return Ok(new ReportSummaryDto(
            totalUsers,
            eventRows.Count,
            totalActiveBookings,
            eventRows));
    }
}
