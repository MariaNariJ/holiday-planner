using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Npgsql;

namespace Tests;

// Own class (and so its own database), like the other tests that insert users and requests.
public class HolidayRequestHoursTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    // Monday to Friday, far enough ahead to pass the notice rules and outside May-September.
    private const string From = "2031-03-03";
    private const string To = "2031-03-07";

    private static object NewRequest() =>
        new { account = "weeks_1_5", fromDate = From, toDate = To, comment = (string?)null };

    [Fact]
    public async Task A_part_time_schedule_costs_the_scheduled_hours()
    {
        var userId = await InsertUserAsync();
        await InsertScheduleAsync(userId, new DateOnly(2030, 1, 1));
        using var client = fixture.CreateAuthenticatedClient("employee", userId);

        var response = await client.PostAsJsonAsync("/api/holiday-requests", NewRequest());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<HolidayRequestDto>();
        Assert.Equal(12m, created!.Hours); // Monday to Wednesday 4 h, Thursday and Friday off
    }

    [Fact]
    public async Task Without_a_schedule_the_default_week_costs_37_hours()
    {
        var userId = await InsertUserAsync();
        using var client = fixture.CreateAuthenticatedClient("employee", userId);

        var response = await client.PostAsJsonAsync("/api/holiday-requests", NewRequest());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<HolidayRequestDto>();
        Assert.Equal(37m, created!.Hours);
    }

    [Fact]
    public async Task A_request_before_the_first_schedule_period_has_no_working_days()
    {
        var userId = await InsertUserAsync();
        await InsertScheduleAsync(userId, new DateOnly(2032, 1, 1));
        using var client = fixture.CreateAuthenticatedClient("employee", userId);

        var response = await client.PostAsJsonAsync("/api/holiday-requests", NewRequest());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<Guid> InsertUserAsync()
    {
        var id = Guid.NewGuid();
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            """
            insert into users (id, email, password_hash, full_name, role, employment_start)
            values (@id, @email, 'not-a-real-hash', 'Hours Test', 'employee', '2020-01-01')
            """, connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("email", $"{id}@test.dk");
        await command.ExecuteNonQueryAsync();
        return id;
    }

    // One period: Monday to Wednesday 08:00-12:00 (4 h a day), Thursday and Friday off.
    private async Task InsertScheduleAsync(Guid userId, DateOnly validFrom)
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            """
            insert into work_schedules (user_id, valid_from, mon_from, mon_to, tue_from, tue_to, wed_from, wed_to)
            values (@userId, @validFrom, '08:00', '12:00', '08:00', '12:00', '08:00', '12:00')
            """, connection);
        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("validFrom", validFrom);
        await command.ExecuteNonQueryAsync();
    }
}