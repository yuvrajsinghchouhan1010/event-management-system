using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EventManagement.Api.DTOs;
using EventManagement.Api.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace EventManagement.Tests;

public class TestApiFactory : WebApplicationFactory<Program>, IDisposable
{
    private readonly string _dbPath = Path.Combine(
        Path.GetTempPath(),
        $"meridian-events-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={_dbPath}");
        builder.UseSetting("Jwt:Key", "TEST-ONLY-SECRET-KEY-FOR-MERIDIAN-EVENTS-32-CHARS");
        builder.UseSetting("SeedAdmin:Email", "admin@meridianevents.com");
        builder.UseSetting("SeedAdmin:Password", "Admin@123!");
        builder.UseSetting("SeedAdmin:Name", "Yuvraj Singh");
    }

    public new void Dispose()
    {
        base.Dispose();
        if (File.Exists(_dbPath))
        {
            try { File.Delete(_dbPath); } catch { /* ignore file lock on cleanup */ }
        }
    }
}

public class ApiIntegrationTests
{
    [Fact]
    public async Task HealthCheck_Returns200()
    {
        using var factory = new TestApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task EndToEnd_Roles_Events_Bookings_And_Reports_Work()
    {
        using var factory = new TestApiFactory();
        using var client = factory.CreateClient();

        // 1. Register a participant
        var regResp = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("Alice", "alice@test.com", "Pass@123"));
        Assert.Equal(HttpStatusCode.Created, regResp.StatusCode);
        var aliceAuth = await regResp.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(aliceAuth);
        Assert.Equal(Roles.Participant, aliceAuth!.User.Role);

        // Participant cannot create events or list users
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", aliceAuth.Token);
        var forbiddenCreate = await client.PostAsJsonAsync("/api/events",
            new CreateEventRequest("Hackathon", null, "Tech", DateTime.UtcNow.AddDays(7), "Auditorium", 2));
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenCreate.StatusCode);

        var forbiddenUsers = await client.GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenUsers.StatusCode);

        // 2. Register a second user to be promoted to Organiser
        var bobReg = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("Bob", "bob@test.com", "Pass@123"));
        var bobAuth = await bobReg.Content.ReadFromJsonAsync<AuthResponse>();

        // 3. Log in as seeded SuperAdmin and promote Bob to Organiser
        var adminLogin = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("admin@meridianevents.com", "Admin@123!"));
        Assert.Equal(HttpStatusCode.OK, adminLogin.StatusCode);
        var adminAuth = await adminLogin.Content.ReadFromJsonAsync<AuthResponse>();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminAuth!.Token);
        var promoteResp = await client.PutAsJsonAsync(
            $"/api/users/{bobAuth!.User.Id}/role",
            new UpdateUserRoleRequest(Roles.Organiser));
        Assert.Equal(HttpStatusCode.OK, promoteResp.StatusCode);

        // Bob logs in again to receive updated JWT with Organiser role
        var bobLogin = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("bob@test.com", "Pass@123"));
        var bobOrganiserAuth = await bobLogin.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.Equal(Roles.Organiser, bobOrganiserAuth!.User.Role);

        // 4. Bob creates a Draft event and publishes it
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bobOrganiserAuth.Token);
        var createEvResp = await client.PostAsJsonAsync("/api/events",
            new CreateEventRequest("Cloud Workshop", "Hands-on Azure", "Cloud", DateTime.UtcNow.AddDays(5), "Room 101", 1));
        Assert.Equal(HttpStatusCode.Created, createEvResp.StatusCode);
        var createdEv = await createEvResp.Content.ReadFromJsonAsync<EventDto>();
        Assert.Equal(EventStatuses.Draft, createdEv!.Status);

        // Draft event is not listed publicly
        client.DefaultRequestHeaders.Authorization = null;
        var publicBeforePublish = await client.GetFromJsonAsync<List<EventDto>>("/api/events");
        Assert.Empty(publicBeforePublish!);

        // Publish event
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bobOrganiserAuth.Token);
        var publishResp = await client.PostAsync($"/api/events/{createdEv.Id}/publish", null);
        Assert.Equal(HttpStatusCode.OK, publishResp.StatusCode);

        // 5. Alice books the single seat; duplicate booking fails; delete event blocked
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", aliceAuth.Token);
        var bookResp = await client.PostAsync($"/api/events/{createdEv.Id}/bookings", null);
        Assert.Equal(HttpStatusCode.Created, bookResp.StatusCode);
        var booking = await bookResp.Content.ReadFromJsonAsync<BookingDto>();

        var dupResp = await client.PostAsync($"/api/events/{createdEv.Id}/bookings", null);
        Assert.Equal(HttpStatusCode.Conflict, dupResp.StatusCode);

        // Organiser cannot delete event while active booking exists
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bobOrganiserAuth.Token);
        var deleteBlocked = await client.DeleteAsync($"/api/events/{createdEv.Id}");
        Assert.Equal(HttpStatusCode.Conflict, deleteBlocked.StatusCode);

        // Report summary reflects 1 active booking and 0 seats left
        var report = await client.GetFromJsonAsync<ReportSummaryDto>("/api/reports/summary");
        Assert.NotNull(report);
        Assert.Equal(1, report!.TotalEvents);
        Assert.Equal(1, report.TotalActiveBookings);
        Assert.Equal(0, report.Events[0].SeatsLeft);

        // Alice cancels booking, then Bob can delete event
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", aliceAuth.Token);
        var cancelResp = await client.DeleteAsync($"/api/bookings/{booking!.Id}");
        Assert.Equal(HttpStatusCode.OK, cancelResp.StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bobOrganiserAuth.Token);
        var deleteOk = await client.DeleteAsync($"/api/events/{createdEv.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteOk.StatusCode);
    }
}
