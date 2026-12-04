using System.ComponentModel.DataAnnotations;

namespace EventManagement.Api.Models;

public static class Roles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string Organiser = "Organiser";
    public const string Participant = "Participant";

    public static readonly string[] All = [SuperAdmin, Organiser, Participant];

    public static bool IsValid(string? role) =>
        !string.IsNullOrWhiteSpace(role) && All.Contains(role, StringComparer.Ordinal);
}

public static class EventStatuses
{
    public const string Draft = "Draft";
    public const string Published = "Published";
    public const string Cancelled = "Cancelled";
}

public static class BookingStatuses
{
    public const string Active = "Active";
    public const string Cancelled = "Cancelled";
}

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string Role { get; set; } = Roles.Participant;

    public ICollection<Event> OrganisedEvents { get; set; } = new List<Event>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}

public class Event
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [MaxLength(100)]
    public string? Category { get; set; }

    public DateTime Date { get; set; }

    [Required]
    [MaxLength(250)]
    public string Venue { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int Capacity { get; set; }

    public int SeatsBooked { get; set; }

    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = EventStatuses.Draft;

    public Guid OrganiserId { get; set; }
    public User? Organiser { get; set; }

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}

public class Booking
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid EventId { get; set; }
    public Event? Event { get; set; }

    public Guid UserId { get; set; }
    public User? User { get; set; }

    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = BookingStatuses.Active;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? CancelledAt { get; set; }
}
