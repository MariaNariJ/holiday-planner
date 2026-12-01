using System.Net;
using Npgsql;

namespace Tests;

// Employee side of cancelling an approved holiday:
// POST /api/holiday-requests/{id}/cancellation-request
public class CancellationRequestTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private static readonly Guid AnnaId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid BoId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public async Task Employee_can_request_cancellation_of_own_approved_future_holiday()
    {
        var id = await InsertHolidayAsync(AnnaId, "approved", fromInDays: 10);

        using var client = fixture.CreateAuthenticatedClient("employee", AnnaId);
        var response = await client.PostAsync($"/api/holiday-requests/{id}/cancellation-request", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(1L, await CountCancellationsAsync(id));
        // The holiday only changes when accounting approves the cancellation.
        Assert.Equal("approved", await GetHolidayStatusAsync(id));
    }

    [Theory]
    [InlineData("pending")]
    [InlineData("denied")]
    [InlineData("cancelled")]
    public async Task Holiday_that_is_not_approved_returns_400(string status)
    {
        var id = await InsertHolidayAsync(AnnaId, status, fromInDays: 10);

        using var client = fixture.CreateAuthenticatedClient("employee", AnnaId);
        var response = await client.PostAsync($"/api/holiday-requests/{id}/cancellation-request", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0L, await CountCancellationsAsync(id));
    }

    [Theory]
    [InlineData(-30)] // in the past
    [InlineData(-1)]  // started yesterday and is still running
    [InlineData(0)]   // starts today
    public async Task Holiday_that_has_started_returns_400(int fromInDays)
    {
        var id = await InsertHolidayAsync(AnnaId, "approved", fromInDays);

        using var client = fixture.CreateAuthenticatedClient("employee", AnnaId);
        var response = await client.PostAsync($"/api/holiday-requests/{id}/cancellation-request", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0L, await CountCancellationsAsync(id));
    }

    [Fact]
    public async Task Second_request_while_one_is_pending_returns_409()
    {
        var id = await InsertHolidayAsync(AnnaId, "approved", fromInDays: 10);

        using var client = fixture.CreateAuthenticatedClient("employee", AnnaId);
        var first = await client.PostAsync($"/api/holiday-requests/{id}/cancellation-request", null);
        var second = await client.PostAsync($"/api/holiday-requests/{id}/cancellation-request", null);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal(1L, await CountCancellationsAsync(id));
    }

    [Fact]
    public async Task Employee_can_ask_again_after_a_denial()
    {
        var id = await InsertHolidayAsync(AnnaId, "approved", fromInDays: 10);
        await InsertCancellationAsync(id, AnnaId, "denied");

        using var client = fixture.CreateAuthenticatedClient("employee", AnnaId);
        var response = await client.PostAsync($"/api/holiday-requests/{id}/cancellation-request", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(2L, await CountCancellationsAsync(id)); // the denied one and the new pending one
    }

    [Fact]
    public async Task Another_employees_holiday_returns_404()
    {
        var id = await InsertHolidayAsync(AnnaId, "approved", fromInDays: 10);

        using var client = fixture.CreateAuthenticatedClient("employee", BoId);
        var response = await client.PostAsync($"/api/holiday-requests/{id}/cancellation-request", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0L, await CountCancellationsAsync(id));
    }

    [Fact]
    public async Task Approved_holiday_cannot_be_cancelled_directly()
    {
        var id = await InsertHolidayAsync(AnnaId, "approved", fromInDays: 10);

        using var client = fixture.CreateAuthenticatedClient("employee", AnnaId);
        var response = await client.PostAsync($"/api/holiday-requests/{id}/cancel", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("approved", await GetHolidayStatusAsync(id));
    }

    // Inserts two employees (once) and one holiday for the given user.
    // The dates are relative to today, so the tests don't age.
    private async Task<Guid> InsertHolidayAsync(Guid userId, string status, int fromInDays)
    {
        var id = Guid.NewGuid();
        var from = DateOnly.FromDateTime(DateTime.Today).AddDays(fromInDays);

        await using var conn = new NpgsqlConnection(fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            insert into users (id, email, password_hash, full_name, role, employment_start) values
            ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'anna@test.dk', 'x', 'Anna Test', 'employee', '2024-01-01'),
            ('bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', 'bo@test.dk', 'x', 'Bo Test', 'employee', '2024-01-01')
            on conflict (id) do nothing;

            insert into holiday_requests (id, user_id, account, from_date, to_date, hours, status)
            values (@id, @userId, 'weeks_1_5', @from, @to, 15, @status);
            """;
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("userId", userId);
        cmd.Parameters.AddWithValue("from", from);
        cmd.Parameters.AddWithValue("to", from.AddDays(5));
        cmd.Parameters.AddWithValue("status", status);
        await cmd.ExecuteNonQueryAsync();

        return id;
    }

    private async Task InsertCancellationAsync(Guid holidayId, Guid requestedBy, string status)
    {
        await using var conn = new NpgsqlConnection(fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            insert into cancellation_requests (holiday_request_id, requested_by, status)
            values (@holidayId, @requestedBy, @status);
            """;
        cmd.Parameters.AddWithValue("holidayId", holidayId);
        cmd.Parameters.AddWithValue("requestedBy", requestedBy);
        cmd.Parameters.AddWithValue("status", status);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task<long> CountCancellationsAsync(Guid holidayId)
    {
        await using var conn = new NpgsqlConnection(fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "select count(*) from cancellation_requests where holiday_request_id = @id";
        cmd.Parameters.AddWithValue("id", holidayId);
        return (long)(await cmd.ExecuteScalarAsync())!;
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