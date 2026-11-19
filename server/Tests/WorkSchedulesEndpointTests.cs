using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Npgsql;
using Tests;
using Xunit;

public class WorkSchedulesEndpointTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task Returns_the_periods_newest_first_with_dates_and_times()
    {
        var userId = await InsertUserAsync();
        await InsertScheduleAsync(userId, new DateOnly(2024, 1, 1), new TimeOnly(8, 0), new TimeOnly(15, 24));
        await InsertScheduleAsync(userId, new DateOnly(2027, 1, 1), new TimeOnly(8, 0), new TimeOnly(12, 0));
        using var client = fixture.CreateAuthenticatedClient("accounting");

        var response = await client.GetAsync($"/api/users/{userId}/work-schedules");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var periods = await response.Content.ReadFromJsonAsync<List<WorkScheduleDto>>();
        Assert.NotNull(periods);
        Assert.Equal(2, periods.Count);

        // Newest first
        Assert.Equal(new DateOnly(2027, 1, 1), periods[0].ValidFrom);
        Assert.Null(periods[0].ValidTo);
        Assert.Equal("08:00", periods[0].Friday!.From);
        Assert.Equal("12:00", periods[0].Friday!.To);

        // The old period ends the day before the new one starts
        Assert.Equal(new DateOnly(2024, 1, 1), periods[1].ValidFrom);
        Assert.Equal(new DateOnly(2026, 12, 31), periods[1].ValidTo);
        Assert.Equal("08:00", periods[1].Monday!.From);
        Assert.Equal("15:24", periods[1].Monday!.To);
    }

    [Fact]
    public async Task A_user_without_a_schedule_gives_an_empty_list()
    {
        var userId = await InsertUserAsync();
        using var client = fixture.CreateAuthenticatedClient("accounting");

        var response = await client.GetAsync($"/api/users/{userId}/work-schedules");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var periods = await response.Content.ReadFromJsonAsync<List<WorkScheduleDto>>();
        Assert.NotNull(periods);
        Assert.Empty(periods);
    }

    [Fact]
    public async Task An_unknown_user_gives_404()
    {
        using var client = fixture.CreateAuthenticatedClient("accounting");

        var response = await client.GetAsync($"/api/users/{Guid.NewGuid()}/work-schedules");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task An_employee_is_not_allowed()
    {
        var userId = await InsertUserAsync();
        using var client = fixture.CreateAuthenticatedClient("employee");

        var response = await client.GetAsync($"/api/users/{userId}/work-schedules");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
    
    [Fact]
    public async Task A_request_without_a_token_gives_401()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.GetAsync($"/api/users/{Guid.NewGuid()}/work-schedules");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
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
            values (@id, @email, 'not-a-real-hash', 'Schedule Test', 'employee', '2020-01-01')
            """, connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("email", $"{id}@test.dk");
        await command.ExecuteNonQueryAsync();
        return id;
    }

    // Inserts one period where Monday to Friday all have the same hours.
    private async Task InsertScheduleAsync(Guid userId, DateOnly validFrom, TimeOnly from, TimeOnly to)
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            """
            insert into work_schedules
                (user_id, valid_from, mon_from, mon_to, tue_from, tue_to, wed_from, wed_to,
                 thu_from, thu_to, fri_from, fri_to)
            values
                (@userId, @validFrom, @from, @to, @from, @to, @from, @to,
                 @from, @to, @from, @to)
            """, connection);
        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("validFrom", validFrom);
        command.Parameters.AddWithValue("from", from);
        command.Parameters.AddWithValue("to", to);
        await command.ExecuteNonQueryAsync();
    }
}