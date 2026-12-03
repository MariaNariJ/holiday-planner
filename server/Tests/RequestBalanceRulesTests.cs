using System.Net;
using System.Net.Http.Json;
using Npgsql;

namespace Tests;

// Create checks the real balance. Each test has its own new employee.
public class RequestBalanceRulesTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    // Started 1 Jan 2031, so by 3 March 2031 they have earned 2 months = 4.16 days.
    // Far in the future, so the notice rules always pass. No schedule = the default 37 h week.
    private static object Request(string account, string from, string to) =>
        new { account, fromDate = from, toDate = to, comment = (string?)null };

    [Fact]
    public async Task Up_to_one_week_of_debt_is_allowed()
    {
        using var client = await NewEmployeeClientAsync();

        // 4.16 − 5 = −0.84 days
        var response = await client.PostAsJsonAsync("/api/holiday-requests", Request("weeks_1_5", "2031-03-03", "2031-03-07"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task More_than_one_week_of_debt_is_refused()
    {
        using var client = await NewEmployeeClientAsync();

        // 4.16 − 10 = −5.84 days
        var response = await client.PostAsJsonAsync("/api/holiday-requests", Request("weeks_1_5", "2031-03-03", "2031-03-14"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("holiday debt", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_pending_request_counts_for_the_next_one()
    {
        using var client = await NewEmployeeClientAsync();
        await client.PostAsJsonAsync("/api/holiday-requests", Request("weeks_1_5", "2031-03-03", "2031-03-07"));

        // 4.16 − 5 (pending) − 5 = −5.84 days
        var response = await client.PostAsJsonAsync("/api/holiday-requests", Request("weeks_1_5", "2031-03-10", "2031-03-14"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task The_6th_week_cannot_go_into_debt()
    {
        using var client = await NewEmployeeClientAsync();

        // Week 6 earned in 2031 can only be used from May 2032, so there is nothing yet.
        var response = await client.PostAsJsonAsync("/api/holiday-requests", Request("week_6", "2031-03-03", "2031-03-07"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("6th week holiday", await response.Content.ReadAsStringAsync());
    }

    private async Task<HttpClient> NewEmployeeClientAsync()
    {
        var id = Guid.NewGuid();
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            insert into users (id, email, password_hash, full_name, role, employment_start)
            values (@id, @email, 'not-a-real-hash', 'Rules Test', 'employee', '2031-01-01')
            """, connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("email", $"{id}@test.dk");
        await command.ExecuteNonQueryAsync();

        return fixture.CreateAuthenticatedClient("employee", id);
    }
}