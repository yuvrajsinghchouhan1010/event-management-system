namespace EventManagement.Api.DTOs;

public record BookingDto(
    Guid Id,
    Guid EventId,
    string EventTitle,
    DateTime EventDate,
    string EventVenue,
    string EventStatus,
    Guid UserId,
    string Status,
    DateTime CreatedAt,
    DateTime? CancelledAt
);

public record EventParticipantBookingDto(
    Guid BookingId,
    Guid UserId,
    string ParticipantName,
    string ParticipantEmail,
    string Status,
    DateTime CreatedAt,
    DateTime? CancelledAt
);
