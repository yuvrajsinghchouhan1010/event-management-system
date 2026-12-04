using System.ComponentModel.DataAnnotations;

namespace EventManagement.Api.DTOs;

public record CreateEventRequest(
    [Required, MaxLength(150)] string Title,
    [MaxLength(2000)] string? Description,
    [MaxLength(100)] string? Category,
    [Required] DateTime Date,
    [Required, MaxLength(250)] string Venue,
    [Range(1, 100000)] int Capacity
);

public record UpdateEventRequest(
    [Required, MaxLength(150)] string Title,
    [MaxLength(2000)] string? Description,
    [MaxLength(100)] string? Category,
    [Required] DateTime Date,
    [Required, MaxLength(250)] string Venue,
    [Range(1, 100000)] int Capacity
);

public record EventDto(
    Guid Id,
    string Title,
    string? Description,
    string? Category,
    DateTime Date,
    string Venue,
    int Capacity,
    int SeatsBooked,
    int SeatsLeft,
    string Status,
    Guid OrganiserId,
    string OrganiserName
);
