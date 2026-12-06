using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Npgsql;
using Tests;

public class HolidayRequestCancellationStatusTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task A_sent_cancellation_shows_as_pending()
    {
        var userId = await InsertUserAsync();
        var holidayId = await InsertApprovedHolidayAsync(userId);
        using var client = fixture.CreateAuthenticatedClient("employee", userId);

        var response = await client.PostAsync($"/api/holiday-requests/{holidayId}/cancellation-request", null);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var mine = await client.GetFromJsonAsync<List<HolidayRequestDto>>("/api/holiday-requests/mine");
        var holiday = Assert.Single(mine!, r => r.Id == holidayId);
        Assert.Equal("pending", holiday.CancellationStatus);
        // Still approved until accounting decides
        Assert.Equal("approved", holiday.Status);
    }

    [Fact]
    public async Task A_denied_cancellation_shows_the_reason()
    {
        var userId = await InsertUserAsync();
        var holidayId = await InsertApprovedHolidayAsync(userId);
        using var employee = fixture.CreateAuthenticatedClient("employee", userId);
        // decided_by must point to a real user
        var accountantId = await InsertUserAsync();
        using var accounting = fixture.CreateAuthenticatedClient("accounting", accountantId);

        await employee.PostAsync($"/api/holiday-requests/{holidayId}/cancellation-request", null);

        // Find the cancellation and deny it
        var pending = await accounting.GetFromJsonAsync<List<CancellationRequestDto>>("/api/cancellation-requests");
        var cancellation = Assert.Single(pending!, c => c.HolidayRequestId == holidayId);
        var denied = await accounting.PostAsJsonAsync($"/api/cancellation-requests/{cancellation.Id}/deny",
            new DenyRequestDto("We are short-staffed that week"));
        Assert.Equal(HttpStatusCode.NoContent, denied.StatusCode);

        var mine = await employee.GetFromJsonAsync<List<HolidayRequestDto>>("/api/holiday-requests/mine");
        var holiday = Assert.Single(mine!, r => r.Id == holidayId);
        Assert.Equal("denied", holiday.CancellationStatus);
        Assert.Equal("We are short-staffed that week", holiday.CancellationReason);
    }

    // Inserts a new employee and returns the id.
    private async Task<Guid> InsertUserAsync()
    {
        var id = Guid.NewGuid();
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            """
            insert into users (id, email, password_hash, full_name, role, employment_start)
            values (@id, @email, 'not-a-real-hash', 'Cancel Test', 'employee', '2020-01-01')
            """, connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("email", $"{id}@test.dk");
        await command.ExecuteNonQueryAsync();
        return id;
    }

    // Inserts approved holiday far in the future and returns the id.
    private async Task<Guid> InsertApprovedHolidayAsync(Guid userId)
    {
        var id = Guid.NewGuid();
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            """
            insert into holiday_requests (id, user_id, account, from_date, to_date, hours, status)
            values (@id, @userId, 'weeks_1_5', '2028-03-06', '2028-03-08', 22.5, 'approved')
            """, connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("userId", userId);
        await command.ExecuteNonQueryAsync();
        return id;
    }
}