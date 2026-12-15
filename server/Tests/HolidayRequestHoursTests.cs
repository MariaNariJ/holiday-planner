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
        using var client = await PartTimeEmployeeAsync();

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

    // A part day on the Monday: the schedule is 08:00-12:00 on Monday to Wednesday.
    private static object PartDayRequest(string date, string? fromTime, string? toTime, string? toDate = null) =>
        new { account = "weeks_1_5", fromDate = date, toDate = toDate ?? date, comment = (string?)null, fromTime, toTime };

    [Fact]
    public async Task A_part_day_costs_the_hours_between_its_times()
    {
        using var client = await PartTimeEmployeeAsync();

        var response = await client.PostAsJsonAsync("/api/holiday-requests", PartDayRequest(From, "09:00:00", "11:30:00"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<HolidayRequestDto>();
        Assert.Equal(2.5m, created!.Hours);
        Assert.Equal(new TimeOnly(9, 0), created.FromTime);
        Assert.Equal(new TimeOnly(11, 30), created.ToTime);
    }

    [Fact]
    public async Task A_part_day_is_stored_with_its_times()
    {
        using var client = await PartTimeEmployeeAsync();

        await client.PostAsJsonAsync("/api/holiday-requests", PartDayRequest(From, "09:00:00", "11:30:00"));

        var mine = await client.GetFromJsonAsync<List<HolidayRequestDto>>("/api/holiday-requests/mine");
        var request = Assert.Single(mine!);
        Assert.Equal(new TimeOnly(9, 0), request.FromTime);
        Assert.Equal(new TimeOnly(11, 30), request.ToTime);
        Assert.Equal(2.5m, request.Hours);
    }

    [Fact]
    public async Task Times_outside_the_working_day_are_rejected()
    {
        using var client = await PartTimeEmployeeAsync();

        // The working day is 08:00-12:00.
        var response = await client.PostAsJsonAsync("/api/holiday-requests", PartDayRequest(From, "07:00:00", "11:00:00"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_part_day_on_a_day_off_is_rejected()
    {
        using var client = await PartTimeEmployeeAsync();

        // 2031-03-06 is the Thursday, which is off in this schedule.
        var response = await client.PostAsJsonAsync("/api/holiday-requests", PartDayRequest("2031-03-06", "09:00:00", "10:00:00"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task The_from_time_must_be_before_the_to_time()
    {
        using var client = await PartTimeEmployeeAsync();

        var response = await client.PostAsJsonAsync("/api/holiday-requests", PartDayRequest(From, "11:00:00", "09:00:00"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_part_day_on_a_public_holiday_is_rejected()
    {
        // 2031-03-12 is a Wednesday, a working day in this schedule, but it is made a public holiday here.
        await InsertPublicHolidayAsync(new DateOnly(2031, 3, 12));
        using var client = await PartTimeEmployeeAsync();

        var response = await client.PostAsJsonAsync("/api/holiday-requests", PartDayRequest("2031-03-12", "09:00:00", "10:00:00"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Giving_only_one_time_is_rejected()
    {
        using var client = await PartTimeEmployeeAsync();

        var response = await client.PostAsJsonAsync("/api/holiday-requests", PartDayRequest(From, "09:00:00", null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_part_day_cannot_span_several_days()
    {
        using var client = await PartTimeEmployeeAsync();

        var response = await client.PostAsJsonAsync("/api/holiday-requests", PartDayRequest(From, "09:00:00", "11:00:00", toDate: "2031-03-04"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task The_same_days_cannot_be_requested_twice()
    {
        using var client = await PartTimeEmployeeAsync();

        var first = await client.PostAsJsonAsync("/api/holiday-requests", NewRequest());
        var second = await client.PostAsJsonAsync("/api/holiday-requests", NewRequest());

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
    }

    [Fact]
    public async Task A_cancelled_request_does_not_block_the_same_days()
    {
        using var client = await PartTimeEmployeeAsync();

        var first = await client.PostAsJsonAsync("/api/holiday-requests", NewRequest());
        var created = await first.Content.ReadFromJsonAsync<HolidayRequestDto>();
        await client.PostAsync($"/api/holiday-requests/{created!.Id}/cancel", null);

        var second = await client.PostAsJsonAsync("/api/holiday-requests", NewRequest());

        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
    }

    // A part-time employee (see InsertScheduleAsync) and a client logged in as them
    private async Task<HttpClient> PartTimeEmployeeAsync()
    {
        var userId = await InsertUserAsync();
        await InsertScheduleAsync(userId, new DateOnly(2030, 1, 1));
        return fixture.CreateAuthenticatedClient("employee", userId);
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

    private async Task InsertPublicHolidayAsync(DateOnly date)
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            "insert into public_holidays (date, name) values (@date, 'Test holiday')", connection);
        command.Parameters.AddWithValue("date", date);
        await command.ExecuteNonQueryAsync();
    }
}