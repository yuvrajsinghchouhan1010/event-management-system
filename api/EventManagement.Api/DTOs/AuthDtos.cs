using System.ComponentModel.DataAnnotations;

namespace EventManagement.Api.DTOs;

public record RegisterRequest(
    [Required, MaxLength(120)] string Name,
    [Required, EmailAddress, MaxLength(200)] string Email,
    [Required, MinLength(6), MaxLength(100)] string Password
);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password
);

public record UserDto(
    Guid Id,
    string Name,
    string Email,
    string Role
);

public record AuthResponse(
    string Token,
    UserDto User
);

public record UpdateUserRoleRequest(
    [Required] string Role
);
