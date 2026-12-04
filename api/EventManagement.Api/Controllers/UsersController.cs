using EventManagement.Api.Data;
using EventManagement.Api.DTOs;
using EventManagement.Api.Extensions;
using EventManagement.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = Roles.SuperAdmin)]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;

    public UsersController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> GetUsers()
    {
        var users = await _db.Users
            .AsNoTracking()
            .OrderBy(u => u.Name)
            .Select(u => new UserDto(u.Id, u.Name, u.Email, u.Role))
            .ToListAsync();

        return Ok(users);
    }

    [HttpPut("{id:guid}/role")]
    public async Task<ActionResult<UserDto>> UpdateUserRole(Guid id, [FromBody] UpdateUserRoleRequest request)
    {
        if (!Roles.IsValid(request.Role))
        {
            return BadRequest(new
            {
                error = $"Invalid role. Allowed values: {string.Join(", ", Roles.All)}."
            });
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is null)
        {
            return NotFound(new { error = "User not found." });
        }

        if (user.Id == User.GetUserId() && !string.Equals(request.Role, Roles.SuperAdmin, StringComparison.Ordinal))
        {
            return BadRequest(new { error = "SuperAdmin cannot demote their own active account." });
        }

        if (string.Equals(user.Role, Roles.SuperAdmin, StringComparison.Ordinal) &&
            !string.Equals(request.Role, Roles.SuperAdmin, StringComparison.Ordinal))
        {
            var superAdminCount = await _db.Users.CountAsync(u => u.Role == Roles.SuperAdmin);
            if (superAdminCount <= 1)
            {
                return BadRequest(new { error = "At least one SuperAdmin must remain in the system." });
            }
        }

        user.Role = request.Role;
        await _db.SaveChangesAsync();

        return Ok(new UserDto(user.Id, user.Name, user.Email, user.Role));
    }
}
