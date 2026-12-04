using EventManagement.Api.Data;
using EventManagement.Api.Models;
using EventManagement.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EventManagement.Tests;

public class BookingServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;
    private readonly BookingService _service;

    public BookingServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();
        _service = new BookingService(_db);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task BookSeat_Succeeds_WhenEventIsPublishedAndHasCapacity()
    {
        var organiser = SeedUser("Organiser One", "org@test.com", Roles.Organiser);
        var participant = SeedUser("Participant One", "p1@test.com", Roles.Participant);
        var ev = SeedEvent(organiser.Id, capacity: 5, status: EventStatuses.Published);

        var result = await _service.BookSeatAsync(ev.Id, participant.Id, Roles.Participant);

        Assert.True(result.Succeeded);
        Assert.Equal(201, result.StatusCode);
        Assert.NotNull(result.Data);
        Assert.Equal(BookingStatuses.Active, result.Data!.Status);

        var refreshedEvent = await _db.Events.AsNoTracking().FirstAsync(e => e.Id == ev.Id);
        Assert.Equal(1, refreshedEvent.SeatsBooked);
    }

    [Fact]
    public async Task BookSeat_RefusesDuplicateBooking_WithAlreadyBooked()
    {
        var organiser = SeedUser("Organiser", "org@test.com", Roles.Organiser);
        var participant = SeedUser("Participant", "p1@test.com", Roles.Participant);
        var ev = SeedEvent(organiser.Id, capacity: 10, status: EventStatuses.Published);

        var first = await _service.BookSeatAsync(ev.Id, participant.Id, Roles.Participant);
        var second = await _service.BookSeatAsync(ev.Id, participant.Id, Roles.Participant);

        Assert.True(first.Succeeded);
        Assert.False(second.Succeeded);
        Assert.Equal(409, second.StatusCode);
        Assert.Equal("already booked", second.Error);

        var refreshedEvent = await _db.Events.AsNoTracking().FirstAsync(e => e.Id == ev.Id);
        Assert.Equal(1, refreshedEvent.SeatsBooked);
    }

    [Fact]
    public async Task BookSeat_CapacityLimit_LastSeatSucceeds_NextRefusedWithEventFull()
    {
        var organiser = SeedUser("Organiser", "org@test.com", Roles.Organiser);
        var p1 = SeedUser("P1", "p1@test.com", Roles.Participant);
        var p2 = SeedUser("P2", "p2@test.com", Roles.Participant);
        var p3 = SeedUser("P3", "p3@test.com", Roles.Participant);
        var ev = SeedEvent(organiser.Id, capacity: 2, status: EventStatuses.Published);

        var r1 = await _service.BookSeatAsync(ev.Id, p1.Id, Roles.Participant);
        var r2 = await _service.BookSeatAsync(ev.Id, p2.Id, Roles.Participant);
        var r3 = await _service.BookSeatAsync(ev.Id, p3.Id, Roles.Participant);

        Assert.True(r1.Succeeded);
        Assert.True(r2.Succeeded); // Last seat booked
        Assert.False(r3.Succeeded); // Next booking refused
        Assert.Equal(409, r3.StatusCode);
        Assert.Equal("event full", r3.Error);

        var refreshedEvent = await _db.Events.AsNoTracking().FirstAsync(e => e.Id == ev.Id);
        Assert.Equal(2, refreshedEvent.SeatsBooked);
        Assert.Equal(refreshedEvent.Capacity, refreshedEvent.SeatsBooked);
    }

    [Fact]
    public async Task CancelBooking_FreesSeatImmediately_AndPreservesHistory()
    {
        var organiser = SeedUser("Organiser", "org@test.com", Roles.Organiser);
        var p1 = SeedUser("P1", "p1@test.com", Roles.Participant);
        var p2 = SeedUser("P2", "p2@test.com", Roles.Participant);
        var ev = SeedEvent(organiser.Id, capacity: 1, status: EventStatuses.Published);

        var booking = await _service.BookSeatAsync(ev.Id, p1.Id, Roles.Participant);
        Assert.True(booking.Succeeded);

        var blocked = await _service.BookSeatAsync(ev.Id, p2.Id, Roles.Participant);
        Assert.False(blocked.Succeeded);
        Assert.Equal("event full", blocked.Error);

        var cancel = await _service.CancelBookingAsync(booking.Data!.Id, p1.Id, Roles.Participant);
        Assert.True(cancel.Succeeded);
        Assert.Equal(BookingStatuses.Cancelled, cancel.Data!.Status);
        Assert.NotNull(cancel.Data.CancelledAt);

        var afterCancelEvent = await _db.Events.AsNoTracking().FirstAsync(e => e.Id == ev.Id);
        Assert.Equal(0, afterCancelEvent.SeatsBooked);

        // Freed seat is available immediately
        var p2Booked = await _service.BookSeatAsync(ev.Id, p2.Id, Roles.Participant);
        Assert.True(p2Booked.Succeeded);

        // Cancelling p2 allows p1 to rebook while keeping old Cancelled booking in history
        await _service.CancelBookingAsync(p2Booked.Data!.Id, p2.Id, Roles.Participant);
        var p1Rebook = await _service.BookSeatAsync(ev.Id, p1.Id, Roles.Participant);
        Assert.True(p1Rebook.Succeeded);

        var p1Bookings = await _db.Bookings.AsNoTracking().Where(b => b.UserId == p1.Id).ToListAsync();
        Assert.Equal(2, p1Bookings.Count);
        Assert.Contains(p1Bookings, b => b.Status == BookingStatuses.Cancelled);
        Assert.Contains(p1Bookings, b => b.Status == BookingStatuses.Active);
    }

    [Fact]
    public async Task CancelBooking_Twice_NeverDropsSeatsBookedBelowZero()
    {
        var organiser = SeedUser("Organiser", "org@test.com", Roles.Organiser);
        var p1 = SeedUser("P1", "p1@test.com", Roles.Participant);
        var ev = SeedEvent(organiser.Id, capacity: 3, status: EventStatuses.Published);

        var booking = await _service.BookSeatAsync(ev.Id, p1.Id, Roles.Participant);
        await _service.CancelBookingAsync(booking.Data!.Id, p1.Id, Roles.Participant);
        await _service.CancelBookingAsync(booking.Data!.Id, p1.Id, Roles.Participant);

        var refreshedEvent = await _db.Events.AsNoTracking().FirstAsync(e => e.Id == ev.Id);
        Assert.Equal(0, refreshedEvent.SeatsBooked);
    }

    [Theory]
    [InlineData(EventStatuses.Draft)]
    [InlineData(EventStatuses.Cancelled)]
    public async Task BookSeat_RefusesNonPublishedEvent(string status)
    {
        var organiser = SeedUser("Organiser", "org@test.com", Roles.Organiser);
        var p1 = SeedUser("P1", "p1@test.com", Roles.Participant);
        var ev = SeedEvent(organiser.Id, capacity: 5, status: status);

        var result = await _service.BookSeatAsync(ev.Id, p1.Id, Roles.Participant);

        Assert.False(result.Succeeded);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task BookSeat_RefusesNonParticipantRole()
    {
        var organiser = SeedUser("Organiser", "org@test.com", Roles.Organiser);
        var ev = SeedEvent(organiser.Id, capacity: 5, status: EventStatuses.Published);

        var result = await _service.BookSeatAsync(ev.Id, organiser.Id, Roles.Organiser);

        Assert.False(result.Succeeded);
        Assert.Equal(403, result.StatusCode);
    }

    private User SeedUser(string name, string email, string role)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = name,
            Email = email,
            PasswordHash = "HASH",
            Role = role
        };
        _db.Users.Add(user);
        _db.SaveChanges();
        return user;
    }

    private Event SeedEvent(Guid organiserId, int capacity, string status)
    {
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = "Tech Summit",
            Description = "Annual conference",
            Category = "Tech",
            Date = DateTime.UtcNow.AddDays(10),
            Venue = "Main Hall",
            Capacity = capacity,
            SeatsBooked = 0,
            Status = status,
            OrganiserId = organiserId
        };
        _db.Events.Add(ev);
        _db.SaveChanges();
        return ev;
    }
}
