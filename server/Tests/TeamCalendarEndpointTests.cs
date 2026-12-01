using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Npgsql;
using Tests;

public class TeamCalendarEndpointTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    // 2028
    private const string March = "/api/team-calendar?from=2028-03-01&to=2028-03-31";

    [Fact]
    public async Task Shows_approved_and_pending_but_not_denied_or_cancelled()
    {
        var userId = await InsertUserAsync();
        await InsertRequestAsync(userId, new DateOnly(2028, 3, 3), new DateOnly(2028, 3, 4), "approved");
        await InsertRequestAsync(userId, new DateOnly(2028, 3, 10), new DateOnly(2028, 3, 10), "pending");
        await InsertRequestAsync(userId, new DateOnly(2028, 3, 17), new DateOnly(2028, 3, 17), "denied");
        await InsertRequestAsync(userId, new DateOnly(2028, 3, 24), new DateOnly(2028, 3, 24), "cancelled");
        using var client = fixture.CreateAuthenticatedClient("employee");

        var team = await client.GetFromJsonAsync<List<TeamMemberDto>>(March);

        Assert.NotNull(team);
        var member = Assert.Single(team, m => m.Id == userId);
        Assert.Equal(2, member.Absences.Count);

        // Oldest first
        Assert.Equal("approved", member.Absences[0].Status);
        Assert.Equal(new DateOnly(2028, 3, 3), member.Absences[0].FromDate);
        Assert.Equal("pending", member.Absences[1].Status);
    }

    [Fact]
    public async Task A_request_across_the_month_boundary_is_included()
    {
        var userId = await InsertUserAsync();
        await InsertRequestAsync(userId, new DateOnly(2028, 2, 26), new DateOnly(2028, 3, 3), "approved");
        using var client = fixture.CreateAuthenticatedClient("employee");

        var team = await client.GetFromJsonAsync<List<TeamMemberDto>>(March);

        Assert.NotNull(team);
        var member = Assert.Single(team, m => m.Id == userId);
        var absence = Assert.Single(member.Absences);

        // Full dates, not cut to the month
        Assert.Equal(new DateOnly(2028, 2, 26), absence.FromDate);
        Assert.Equal(new DateOnly(2028, 3, 3), absence.ToDate);
    }

    [Fact]
    public async Task A_request_outside_the_period_is_left_out()
    {
        var userId = await InsertUserAsync();
        await InsertRequestAsync(userId, new DateOnly(2028, 2, 10), new DateOnly(2028, 2, 28), "approved");
        await InsertRequestAsync(userId, new DateOnly(2028, 4, 1), new DateOnly(2028, 4, 4), "approved");
        using var client = fixture.CreateAuthenticatedClient("employee");

        var team = await client.GetFromJsonAsync<List<TeamMemberDto>>(March);

        Assert.NotNull(team);
        var member = Assert.Single(team, m => m.Id == userId);
        Assert.Empty(member.Absences);
    }

    [Fact]
    public async Task An_employee_without_holiday_still_gets_a_row()
    {
        var userId = await InsertUserAsync();
        using var client = fixture.CreateAuthenticatedClient("employee");

        var team = await client.GetFromJsonAsync<List<TeamMemberDto>>(March);

        Assert.NotNull(team);
        var member = Assert.Single(team, m => m.Id == userId);
        Assert.Empty(member.Absences);
    }

    [Fact]
    public async Task Employees_are_sorted_by_name()
    {
        var zoe = await InsertUserAsync("Zoe Team Test");
        var anna = await InsertUserAsync("Anna Team Test");
        using var client = fixture.CreateAuthenticatedClient("employee");

        var team = await client.GetFromJsonAsync<List<TeamMemberDto>>(March);

        Assert.NotNull(team);
        var annaIndex = team.FindIndex(m => m.Id == anna);
        var zoeIndex = team.FindIndex(m => m.Id == zoe);
        Assert.True(annaIndex < zoeIndex);
    }

    [Fact]
    public async Task Comments_are_never_in_the_response()
    {
        var userId = await InsertUserAsync();
        await InsertRequestAsync(userId, new DateOnly(2028, 3, 5), new DateOnly(2028, 3, 5), "approved",
            "Private doctor visit");
        using var client = fixture.CreateAuthenticatedClient("employee");

        var json = await client.GetStringAsync(March);

        // Check the raw JSON
        Assert.DoesNotContain("Private doctor visit", json);
        Assert.DoesNotContain("comment", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("hours", json, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("employee")]
    [InlineData("accounting")]
    [InlineData("system_owner")]
    public async Task Any_logged_in_role_can_see_the_calendar(string role)
    {
        using var client = fixture.CreateAuthenticatedClient(role);

        var response = await client.GetAsync(March);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task From_after_to_gives_400()
    {
        using var client = fixture.CreateAuthenticatedClient("employee");

        var response = await client.GetAsync("/api/team-calendar?from=2028-03-31&to=2028-03-01");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_too_long_period_gives_400()
    {
        using var client = fixture.CreateAuthenticatedClient("employee");

        var response = await client.GetAsync("/api/team-calendar?from=2028-01-01&to=2028-12-31");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_request_without_a_token_gives_401()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.GetAsync(March);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // Inserts a new employee and returns the id.
    private async Task<Guid> InsertUserAsync(string fullName = "Team Test")
    {
        var id = Guid.NewGuid();
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            """
            insert into users (id, email, password_hash, full_name, role, employment_start)
            values (@id, @email, 'not-a-real-hash', @fullName, 'employee', '2020-01-01')
            """, connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("email", $"{id}@test.dk");
        command.Parameters.AddWithValue("fullName", fullName);
        await command.ExecuteNonQueryAsync();
        return id;
    }

    // Inserts one holiday request.
    private async Task InsertRequestAsync(Guid userId, DateOnly from, DateOnly to, string status,
        string? comment = null)
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            """
            insert into holiday_requests (user_id, account, from_date, to_date, hours, status, comment)
            values (@userId, 'weeks_1_5', @from, @to, 7.5, @status, @comment)
            """, connection);
        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("from", from);
        command.Parameters.AddWithValue("to", to);
        command.Parameters.AddWithValue("status", status);
        command.Parameters.AddWithValue("comment", (object?)comment ?? DBNull.Value);
        await command.ExecuteNonQueryAsync();
    }
}