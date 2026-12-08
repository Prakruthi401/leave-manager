using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LeaveManager.Dtos;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace LeaveManager.Tests;

public class AuthAndLeaveApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public AuthAndLeaveApiTests(WebApplicationFactory<Program> factory)
    {
        // Tests use a SQLite file so no SQL Server is needed.
        Environment.SetEnvironmentVariable("Database__Provider", "Sqlite");
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", "Data Source=leave-tests.db");
        _factory = factory;
    }

    private async Task<HttpClient> LoginAsync(string email, string password)
    {
        var client = _factory.CreateClient();
        var res = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = password });
        res.EnsureSuccessStatusCode();
        var auth = await res.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);
        return client;
    }

    [Fact]
    public async Task Wrong_password_returns_401()
    {
        var client = _factory.CreateClient();
        var res = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = "ravi@demo.test", Password = "nope" });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Leave_endpoints_need_a_token()
    {
        var res = await _factory.CreateClient().GetAsync("/api/leaves/mine");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Employee_cannot_list_all_requests()
    {
        var client = await LoginAsync("ravi@demo.test", "Employee@123");
        var res = await client.GetAsync("/api/leaves");
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task Manager_can_list_all_requests()
    {
        var client = await LoginAsync("manager@demo.test", "Manager@123");
        var res = await client.GetAsync("/api/leaves");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task Leave_in_the_past_is_rejected_with_400()
    {
        var client = await LoginAsync("meena@demo.test", "Employee@123");
        var res = await client.PostAsJsonAsync("/api/leaves", new CreateLeaveRequest
        {
            Type = LeaveManager.Models.LeaveType.Casual,
            StartDate = new DateOnly(2020, 1, 6),
            EndDate = new DateOnly(2020, 1, 7),
            Reason = "Too late"
        });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }
}
