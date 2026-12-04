using EventManagement.Api.Data;
using EventManagement.Api.DTOs;
using EventManagement.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Api.Services;

public record ServiceResult<T>(bool Succeeded, int StatusCode, string? Error, T? Data)
{
    public static ServiceResult<T> Ok(T data, int statusCode = 200) => new(true, statusCode, null, data);
    public static ServiceResult<T> Fail(int statusCode, string error) => new(false, statusCode, error, default);
}

public interface IBookingService
{
    Task<ServiceResult<BookingDto>> BookSeatAsync(Guid eventId, Guid userId, string userRole);
    Task<ServiceResult<BookingDto>> CancelBookingAsync(Guid bookingId, Guid actorUserId, string actorRole);
}

public class BookingService : IBookingService
{
    private readonly AppDbContext _db;

    public BookingService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResult<BookingDto>> BookSeatAsync(Guid eventId, Guid userId, string userRole)
    {
        // 1. Check the user is logged in and has the Participant role.
        if (!string.Equals(userRole, Roles.Participant, StringComparison.Ordinal))
        {
            return ServiceResult<BookingDto>.Fail(403, "Only Participants can book seats.");
        }

        // 2. Check the event Status is Published. If not, refuse.
        var evSnapshot = await _db.Events
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == eventId);

        if (evSnapshot is null)
        {
            return ServiceResult<BookingDto>.Fail(404, "Event not found.");
        }

        if (!string.Equals(evSnapshot.Status, EventStatuses.Published, StringComparison.Ordinal))
        {
            return ServiceResult<BookingDto>.Fail(400, "Only published events can be booked.");
        }

        // 3. Check no Active booking exists for this user and event. If one exists, refuse with "already booked".
        var alreadyBooked = await _db.Bookings
            .AsNoTracking()
            .AnyAsync(b => b.EventId == eventId && b.UserId == userId && b.Status == BookingStatuses.Active);

        if (alreadyBooked)
        {
            return ServiceResult<BookingDto>.Fail(409, "already booked");
        }

        // 4. Start a database transaction.
        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            // 5. Re-read the event row and check SeatsBooked is less than Capacity. If not, refuse with "event full".
            var currentEvent = await _db.Events
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == eventId);

            if (currentEvent is null)
            {
                await tx.RollbackAsync();
                return ServiceResult<BookingDto>.Fail(404, "Event not found.");
            }

            if (!string.Equals(currentEvent.Status, EventStatuses.Published, StringComparison.Ordinal))
            {
                await tx.RollbackAsync();
                return ServiceResult<BookingDto>.Fail(400, "Only published events can be booked.");
            }

            if (currentEvent.SeatsBooked >= currentEvent.Capacity)
            {
                await tx.RollbackAsync();
                return ServiceResult<BookingDto>.Fail(409, "event full");
            }

            // 6. Atomically add 1 to SeatsBooked only while SeatsBooked < Capacity, then insert Active booking.
            var updatedRows = await _db.Events
                .Where(e =>
                    e.Id == eventId &&
                    e.Status == EventStatuses.Published &&
                    e.SeatsBooked < e.Capacity)
                .ExecuteUpdateAsync(s => s.SetProperty(e => e.SeatsBooked, e => e.SeatsBooked + 1));

            if (updatedRows == 0)
            {
                await tx.RollbackAsync();
                return ServiceResult<BookingDto>.Fail(409, "event full");
            }

            var booking = new Booking
            {
                Id = Guid.NewGuid(),
                EventId = eventId,
                UserId = userId,
                Status = BookingStatuses.Active,
                CreatedAt = DateTime.UtcNow,
                CancelledAt = null
            };

            _db.Bookings.Add(booking);
            await _db.SaveChangesAsync();

            // 7. Commit. Return the booking.
            await tx.CommitAsync();

            return ServiceResult<BookingDto>.Ok(
                new BookingDto(
                    booking.Id,
                    currentEvent.Id,
                    currentEvent.Title,
                    currentEvent.Date,
                    currentEvent.Venue,
                    currentEvent.Status,
                    booking.UserId,
                    booking.Status,
                    booking.CreatedAt,
                    booking.CancelledAt),
                statusCode: 201);
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync();
            return ServiceResult<BookingDto>.Fail(409, "already booked");
        }
    }

    public async Task<ServiceResult<BookingDto>> CancelBookingAsync(Guid bookingId, Guid actorUserId, string actorRole)
    {
        var bookingInfo = await _db.Bookings
            .AsNoTracking()
            .Include(b => b.Event)
            .FirstOrDefaultAsync(b => b.Id == bookingId);

        if (bookingInfo is null || bookingInfo.Event is null)
        {
            return ServiceResult<BookingDto>.Fail(404, "Booking not found.");
        }

        // 1. Check the user owns the booking, or is Admin or the event owner.
        var isAllowed = bookingInfo.UserId == actorUserId
            || string.Equals(actorRole, Roles.SuperAdmin, StringComparison.Ordinal)
            || bookingInfo.Event.OrganiserId == actorUserId;

        if (!isAllowed)
        {
            return ServiceResult<BookingDto>.Fail(403, "You are not permitted to cancel this booking.");
        }

        // 2. Check the booking is Active. If not, do nothing.
        if (!string.Equals(bookingInfo.Status, BookingStatuses.Active, StringComparison.Ordinal))
        {
            return ServiceResult<BookingDto>.Ok(ToDto(bookingInfo, bookingInfo.Event));
        }

        // 3. Set Status to Cancelled, set CancelledAt, and subtract 1 from SeatsBooked, in one transaction.
        await using var tx = await _db.Database.BeginTransactionAsync();

        var cancelledAt = DateTime.UtcNow;
        var updatedBookingRows = await _db.Bookings
            .Where(b => b.Id == bookingId && b.Status == BookingStatuses.Active)
            .ExecuteUpdateAsync(s => s
                .SetProperty(b => b.Status, BookingStatuses.Cancelled)
                .SetProperty(b => b.CancelledAt, cancelledAt));

        if (updatedBookingRows == 0)
        {
            await tx.CommitAsync();
            var latest = await _db.Bookings.AsNoTracking().Include(b => b.Event).FirstAsync(b => b.Id == bookingId);
            return ServiceResult<BookingDto>.Ok(ToDto(latest, latest.Event!));
        }

        await _db.Events
            .Where(e => e.Id == bookingInfo.EventId && e.SeatsBooked > 0)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.SeatsBooked, e => e.SeatsBooked - 1));

        await tx.CommitAsync();

        return ServiceResult<BookingDto>.Ok(
            new BookingDto(
                bookingInfo.Id,
                bookingInfo.EventId,
                bookingInfo.Event.Title,
                bookingInfo.Event.Date,
                bookingInfo.Event.Venue,
                bookingInfo.Event.Status,
                bookingInfo.UserId,
                BookingStatuses.Cancelled,
                bookingInfo.CreatedAt,
                cancelledAt));
    }

    private static BookingDto ToDto(Booking b, Event e) =>
        new(
            b.Id,
            b.EventId,
            e.Title,
            e.Date,
            e.Venue,
            e.Status,
            b.UserId,
            b.Status,
            b.CreatedAt,
            b.CancelledAt);
}
