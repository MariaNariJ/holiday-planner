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
    
    // A new period: Monday to Friday 08:00-12:00.
    private static CreateWorkScheduleDto NewPeriod(DateOnly validFrom) => new(
        validFrom,
        new WeekdayHoursInputDto("08:00", "12:00"),
        new WeekdayHoursInputDto("08:00", "12:00"),
        new WeekdayHoursInputDto("08:00", "12:00"),
        new WeekdayHoursInputDto("08:00", "12:00"),
        new WeekdayHoursInputDto("08:00", "12:00"));

    [Fact]
    public async Task A_system_owner_can_read_the_history()
    {
        var userId = await InsertUserAsync();
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.GetAsync($"/api/users/{userId}/work-schedules");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Adding_a_period_returns_201_and_keeps_the_old_period()
    {
        var userId = await InsertUserAsync();
        await InsertScheduleAsync(userId, new DateOnly(2024, 1, 1), new TimeOnly(8, 0), new TimeOnly(15, 24));
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.PostAsJsonAsync(
            $"/api/users/{userId}/work-schedules", NewPeriod(new DateOnly(2027, 1, 1)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<WorkScheduleDto>();
        Assert.NotNull(created);
        Assert.Equal(new DateOnly(2027, 1, 1), created.ValidFrom);
        Assert.Null(created.ValidTo);
        Assert.Equal("08:00", created.Monday!.From);
        Assert.Equal("12:00", created.Monday!.To);

        // The old period is still there, now ending the day before the new one starts.
        var history = await client.GetFromJsonAsync<List<WorkScheduleDto>>($"/api/users/{userId}/work-schedules");
        Assert.NotNull(history);
        Assert.Equal(2, history.Count);
        Assert.Equal(new DateOnly(2026, 12, 31), history[1].ValidTo);
        Assert.Equal("15:24", history[1].Monday!.To);
    }

    [Fact]
    public async Task The_first_period_of_a_user_without_a_schedule_is_accepted()
    {
        var userId = await InsertUserAsync();
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.PostAsJsonAsync(
            $"/api/users/{userId}/work-schedules", NewPeriod(new DateOnly(2025, 1, 1)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task A_period_starting_on_the_same_date_as_an_existing_one_gives_409()
    {
        var userId = await InsertUserAsync();
        await InsertScheduleAsync(userId, new DateOnly(2027, 1, 1), new TimeOnly(8, 0), new TimeOnly(12, 0));
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.PostAsJsonAsync(
            $"/api/users/{userId}/work-schedules", NewPeriod(new DateOnly(2027, 1, 1)));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task A_period_starting_before_an_existing_one_gives_409_and_nothing_is_added()
    {
        var userId = await InsertUserAsync();
        await InsertScheduleAsync(userId, new DateOnly(2027, 1, 1), new TimeOnly(8, 0), new TimeOnly(12, 0));
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.PostAsJsonAsync(
            $"/api/users/{userId}/work-schedules", NewPeriod(new DateOnly(2026, 1, 1)));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var history = await client.GetFromJsonAsync<List<WorkScheduleDto>>($"/api/users/{userId}/work-schedules");
        Assert.NotNull(history);
        Assert.Single(history);
    }

    [Fact]
    public async Task A_to_time_that_is_not_after_the_from_time_gives_400()
    {
        var userId = await InsertUserAsync();
        using var client = fixture.CreateAuthenticatedClient("system_owner");
        var input = NewPeriod(new DateOnly(2027, 1, 1)) with { Monday = new WeekdayHoursInputDto("12:00", "08:00") };

        var response = await client.PostAsJsonAsync($"/api/users/{userId}/work-schedules", input);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_day_with_only_a_from_time_gives_400()
    {
        var userId = await InsertUserAsync();
        using var client = fixture.CreateAuthenticatedClient("system_owner");
        var body = new { validFrom = "2027-01-01", monday = new { from = "08:00" } };

        var response = await client.PostAsJsonAsync($"/api/users/{userId}/work-schedules", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Adding_a_period_for_an_unknown_user_gives_404()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.PostAsJsonAsync(
            $"/api/users/{Guid.NewGuid()}/work-schedules", NewPeriod(new DateOnly(2027, 1, 1)));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // Case clarification: accounting may also change the schedule
    [Fact]
    public async Task Accounting_can_add_a_period()
    {
        var userId = await InsertUserAsync();
        using var client = fixture.CreateAuthenticatedClient("accounting");

        var response = await client.PostAsJsonAsync(
            $"/api/users/{userId}/work-schedules", NewPeriod(new DateOnly(2027, 1, 1)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task An_employee_cannot_add_a_period()
    {
        var userId = await InsertUserAsync();
        using var client = fixture.CreateAuthenticatedClient("employee");

        var response = await client.PostAsJsonAsync(
            $"/api/users/{userId}/work-schedules", NewPeriod(new DateOnly(2027, 1, 1)));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Adding_a_period_without_a_token_gives_401()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            $"/api/users/{Guid.NewGuid()}/work-schedules", NewPeriod(new DateOnly(2027, 1, 1)));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
    
        // ---- GET api/me/work-schedules (the logged-in user's own schedule) ----

    [Theory]
    [InlineData("employee")]
    [InlineData("accounting")]
    [InlineData("system_owner")]
    public async Task Me_returns_own_periods_newest_first_for_any_role(string role)
    {
        var userId = await InsertUserAsync();
        await InsertScheduleAsync(userId, new DateOnly(2024, 1, 1), new TimeOnly(8, 0), new TimeOnly(15, 24));
        await InsertScheduleAsync(userId, new DateOnly(2027, 1, 1), new TimeOnly(8, 0), new TimeOnly(12, 0));
        using var client = fixture.CreateAuthenticatedClient(role, userId);

        var response = await client.GetAsync("/api/me/work-schedules");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var periods = await response.Content.ReadFromJsonAsync<List<WorkScheduleDto>>();
        Assert.NotNull(periods);
        Assert.Equal(2, periods.Count);
        Assert.Equal(new DateOnly(2027, 1, 1), periods[0].ValidFrom);
        Assert.Null(periods[0].ValidTo);
        Assert.Equal(new DateOnly(2024, 1, 1), periods[1].ValidFrom);
        Assert.Equal(new DateOnly(2026, 12, 31), periods[1].ValidTo);
    }

    [Fact]
    public async Task Me_never_returns_another_users_periods()
    {
        var me = await InsertUserAsync();
        var someoneElse = await InsertUserAsync();
        await InsertScheduleAsync(me, new DateOnly(2024, 1, 1), new TimeOnly(8, 0), new TimeOnly(16, 0));
        await InsertScheduleAsync(someoneElse, new DateOnly(2025, 1, 1), new TimeOnly(9, 0), new TimeOnly(13, 0));
        await InsertScheduleAsync(someoneElse, new DateOnly(2026, 1, 1), new TimeOnly(9, 0), new TimeOnly(14, 0));
        using var client = fixture.CreateAuthenticatedClient("employee", me);

        var response = await client.GetAsync("/api/me/work-schedules");

        var periods = await response.Content.ReadFromJsonAsync<List<WorkScheduleDto>>();
        Assert.NotNull(periods);
        var only = Assert.Single(periods);
        Assert.Equal(new DateOnly(2024, 1, 1), only.ValidFrom);
    }

    [Fact]
    public async Task Me_for_a_user_without_a_schedule_gives_an_empty_list()
    {
        var userId = await InsertUserAsync();
        using var client = fixture.CreateAuthenticatedClient("employee", userId);

        var response = await client.GetAsync("/api/me/work-schedules");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var periods = await response.Content.ReadFromJsonAsync<List<WorkScheduleDto>>();
        Assert.NotNull(periods);
        Assert.Empty(periods);
    }

    [Fact]
    public async Task Me_without_a_token_gives_401()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.GetAsync("/api/me/work-schedules");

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