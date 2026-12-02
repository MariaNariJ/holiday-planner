using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Npgsql;

namespace Tests;

// Accounting side of cancelling an approved holiday: /api/cancellation-requests
public class CancellationDecisionTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private static readonly Guid AnnaId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid AccountingUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task Approve_cancels_the_holiday()
    {
        var holidayId = await InsertHolidayAsync("approved", fromInDays: 10);
        var id = await InsertCancellationAsync(holidayId, "pending");

        using var client = fixture.CreateAuthenticatedClient("accounting");
        var response = await client.PostAsync($"/api/cancellation-requests/{id}/approve", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var row = await GetCancellationAsync(id);
        Assert.Equal("approved", row.Status);
        Assert.Equal(AccountingUserId, row.DecidedBy);
        Assert.NotNull(row.DecidedAt);
        Assert.Equal("cancelled", await GetHolidayStatusAsync(holidayId));
    }

    [Fact]
    public async Task Deny_leaves_the_holiday_approved()
    {
        var holidayId = await InsertHolidayAsync("approved", fromInDays: 10);
        var id = await InsertCancellationAsync(holidayId, "pending");

        using var client = fixture.CreateAuthenticatedClient("accounting");
        var response = await client.PostAsJsonAsync(
            $"/api/cancellation-requests/{id}/deny", new { comment = "Too busy that week" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var row = await GetCancellationAsync(id);
        Assert.Equal("denied", row.Status);
        Assert.Equal(AccountingUserId, row.DecidedBy);
        Assert.NotNull(row.DecidedAt);
        Assert.Equal("Too busy that week", row.DecisionComment);
        Assert.Equal("approved", await GetHolidayStatusAsync(holidayId));
    }

    [Fact]
    public async Task Approve_after_the_holiday_has_started_returns_409()
    {
        // The request was sent in time, but the holiday started before accounting decided.
        var holidayId = await InsertHolidayAsync("approved", fromInDays: 0);
        var id = await InsertCancellationAsync(holidayId, "pending");

        using var client = fixture.CreateAuthenticatedClient("accounting");
        var response = await client.PostAsync($"/api/cancellation-requests/{id}/approve", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("pending", (await GetCancellationAsync(id)).Status);
        Assert.Equal("approved", await GetHolidayStatusAsync(holidayId));
    }

    [Theory]
    [InlineData("approved")]
    [InlineData("denied")]
    public async Task Already_decided_request_returns_409_and_is_unchanged(string status)
    {
        var holidayId = await InsertHolidayAsync("approved", fromInDays: 10);
        var id = await InsertCancellationAsync(holidayId, status);

        using var client = fixture.CreateAuthenticatedClient("accounting");
        var response = await client.PostAsync($"/api/cancellation-requests/{id}/approve", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(status, (await GetCancellationAsync(id)).Status);
        Assert.Equal("approved", await GetHolidayStatusAsync(holidayId));
    }

    [Theory]
    [InlineData("approve")]
    [InlineData("deny")]
    public async Task Unknown_id_returns_404(string action)
    {
        using var client = fixture.CreateAuthenticatedClient("accounting");
        var response = await client.PostAsync($"/api/cancellation-requests/{Guid.NewGuid()}/{action}", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("approve")]
    [InlineData("deny")]
    public async Task Employee_cannot_decide_returns_403(string action)
    {
        var holidayId = await InsertHolidayAsync("approved", fromInDays: 10);
        var id = await InsertCancellationAsync(holidayId, "pending");

        using var client = fixture.CreateAuthenticatedClient("employee", AnnaId);
        var response = await client.PostAsync($"/api/cancellation-requests/{id}/{action}", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("pending", (await GetCancellationAsync(id)).Status);
        Assert.Equal("approved", await GetHolidayStatusAsync(holidayId));
    }

    [Fact]
    public async Task Employee_cannot_list_cancellation_requests()
    {
        using var client = fixture.CreateAuthenticatedClient("employee", AnnaId);
        var response = await client.GetAsync("/api/cancellation-requests");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task List_returns_pending_by_default_and_handled_on_request()
    {
        var pending = await InsertCancellationAsync(await InsertHolidayAsync("approved", 10), "pending");
        var approved = await InsertCancellationAsync(await InsertHolidayAsync("cancelled", 20), "approved");
        var denied = await InsertCancellationAsync(await InsertHolidayAsync("approved", 30), "denied");

        using var client = fixture.CreateAuthenticatedClient("accounting");

        var pendingList = await client.GetFromJsonAsync<List<CancellationRequestDto>>("/api/cancellation-requests");
        Assert.NotNull(pendingList);
        Assert.Contains(pendingList, r => r.Id == pending && r.EmployeeName == "Anna Test" && r.Status == "pending");
        Assert.DoesNotContain(pendingList, r => r.Id == approved);
        Assert.DoesNotContain(pendingList, r => r.Id == denied);

        var handledList = await client.GetFromJsonAsync<List<CancellationRequestDto>>(
            "/api/cancellation-requests?status=handled");
        Assert.NotNull(handledList);
        Assert.Contains(handledList, r => r.Id == approved && r.Status == "approved");
        Assert.Contains(handledList, r => r.Id == denied && r.Status == "denied");
        Assert.DoesNotContain(handledList, r => r.Id == pending);
    }

    [Fact]
    public async Task List_with_unknown_status_returns_400()
    {
        using var client = fixture.CreateAuthenticatedClient("accounting");
        var response = await client.GetAsync("/api/cancellation-requests?status=nonsense");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // Inserts the employee and the accounting user (once) and one holiday for the employee.
    // The dates are relative to today, so the tests don't age.
    private async Task<Guid> InsertHolidayAsync(string status, int fromInDays)
    {
        var id = Guid.NewGuid();
        var from = DateOnly.FromDateTime(DateTime.Today).AddDays(fromInDays);

        await using var conn = new NpgsqlConnection(fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            insert into users (id, email, password_hash, full_name, role, employment_start) values
            ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'anna@test.dk', 'x', 'Anna Test', 'employee', '2024-01-01'),
            ('22222222-2222-2222-2222-222222222222', 'accounting@test.dk', 'x', 'Anders Test', 'accounting', '2024-01-01')
            on conflict (id) do nothing;

            insert into holiday_requests (id, user_id, account, from_date, to_date, hours, status)
            values (@id, @userId, 'weeks_1_5', @from, @to, 15, @status);
            """;
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("userId", AnnaId);
        cmd.Parameters.AddWithValue("from", from);
        cmd.Parameters.AddWithValue("to", from.AddDays(5));
        cmd.Parameters.AddWithValue("status", status);
        await cmd.ExecuteNonQueryAsync();

        return id;
    }

    private async Task<Guid> InsertCancellationAsync(Guid holidayId, string status)
    {
        var id = Guid.NewGuid();

        await using var conn = new NpgsqlConnection(fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            insert into cancellation_requests (id, holiday_request_id, requested_by, status)
            values (@id, @holidayId, @requestedBy, @status);
            """;
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("holidayId", holidayId);
        cmd.Parameters.AddWithValue("requestedBy", AnnaId);
        cmd.Parameters.AddWithValue("status", status);
        await cmd.ExecuteNonQueryAsync();

        return id;
    }

    private async Task<(string Status, Guid? DecidedBy, DateTime? DecidedAt, string? DecisionComment)>
        GetCancellationAsync(Guid id)
    {
        await using var conn = new NpgsqlConnection(fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            select status, decided_by, decided_at, decision_comment
            from cancellation_requests where id = @id
            """;
        cmd.Parameters.AddWithValue("id", id);
        await using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();

        return (
            reader.GetString(0),
            reader.IsDBNull(1) ? (Guid?)null : reader.GetGuid(1),
            reader.IsDBNull(2) ? (DateTime?)null : reader.GetDateTime(2),
            reader.IsDBNull(3) ? null : reader.GetString(3));
    }

    private async Task<string> GetHolidayStatusAsync(Guid id)
    {
        await using var conn = new NpgsqlConnection(fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "select status from holiday_requests where id = @id";
        cmd.Parameters.AddWithValue("id", id);
        return (string)(await cmd.ExecuteScalarAsync())!;
    }
}