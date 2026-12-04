namespace EventManagement.Api.DTOs;

public record EventReportRowDto(
    Guid EventId,
    string Title,
    string? Category,
    DateTime Date,
    string Venue,
    string Status,
    int SeatsBooked,
    int Capacity,
    int SeatsLeft
);

public record ReportSummaryDto(
    int TotalUsers,
    int TotalEvents,
    int TotalActiveBookings,
    IReadOnlyList<EventReportRowDto> Events
);
