using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Npgsql;

namespace Tests;

public class BalanceEndpointTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    // 4 × 7.5 h + 7 h = 37 h
    private static readonly object FullWeek = new
    {
        monday = new { from = "08:00", to = "15:30" },
        tuesday = new { from = "08:00", to = "15:30" },
        wednesday = new { from = "08:00", to = "15:30" },
        thursday = new { from = "08:00", to = "15:30" },
        friday = new { from = "08:00", to = "15:00" },
    };

    [Fact]
    public async Task An_employee_sees_their_own_balance_on_a_date()
    {
        var id = await CreateEmployeeAsync();
        using var client = fixture.CreateAuthenticatedClient("employee", id);

        var balance = await client.GetFromJsonAsync<BalanceDto>("/api/me/balance?date=2026-09-30");

        // One month full time: 2.08 days × 7.4 h = 15.39 h. Week 6 can't be used before 1 May.
        Assert.Equal(15.39m, balance!.Weeks1To5.Available);
        Assert.Equal(0m, balance.Week6.Available);
    }

    [Fact]
    public async Task Without_a_date_the_balance_is_for_today()
    {
        var id = await CreateEmployeeAsync();
        using var client = fixture.CreateAuthenticatedClient("employee", id);

        var response = await client.GetAsync("/api/me/balance");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Approved_counts_as_used_pending_as_pending_and_denied_is_ignored()
    {
        var id = await CreateEmployeeAsync();
        await InsertRequestAsync(id, new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 5), "approved");
        await InsertRequestAsync(id, new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), "pending");
        await InsertRequestAsync(id, new DateOnly(2027, 4, 5), new DateOnly(2027, 4, 9), "denied");
        using var client = fixture.CreateAuthenticatedClient("employee", id);

        var balance = await client.GetFromJsonAsync<BalanceDto>("/api/me/balance?date=2027-06-30");

        // Sep 2026 – Jun 2027 = 10 months = 153.92 h
        Assert.Equal(153.92m, balance!.Weeks1To5.Earned);
        Assert.Equal(37m, balance.Weeks1To5.Used);
        Assert.Equal(37m, balance.Weeks1To5.Pending);
        Assert.Equal(79.92m, balance.Weeks1To5.Available);
    }

    [Theory]
    [InlineData("accounting")]
    [InlineData("system_owner")]
    public async Task Accounting_and_the_system_owner_can_see_an_employees_balance(string role)
    {
        var id = await CreateEmployeeAsync();
        using var client = fixture.CreateAuthenticatedClient(role);

        var balance = await client.GetFromJsonAsync<BalanceDto>($"/api/users/{id}/balance?date=2026-09-30");

        Assert.Equal(15.39m, balance!.Weeks1To5.Available);
    }

    [Fact]
    public async Task An_employee_cannot_see_someone_elses_balance()
    {
        var id = await CreateEmployeeAsync();
        using var client = fixture.CreateAuthenticatedClient("employee");

        var response = await client.GetAsync($"/api/users/{id}/balance");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task An_unknown_user_gives_404()
    {
        using var client = fixture.CreateAuthenticatedClient("accounting");

        var response = await client.GetAsync($"/api/users/{Guid.NewGuid()}/balance");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Without_a_token_gives_401()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.GetAsync("/api/me/balance");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // A new employee every time, so tests don't share holiday requests.
    private async Task<Guid> CreateEmployeeAsync()
    {
        using var owner = fixture.CreateAuthenticatedClient("system_owner");
        var response = await owner.PostAsJsonAsync("/api/users", new
        {
            fullName = "Balance Person",
            email = $"{Guid.NewGuid()}@businessesbjerg.com",
            role = "employee",
            employmentStart = "2026-09-01",
            temporaryPassword = "long-enough-pw",
            schedule = FullWeek,
        });
        response.EnsureSuccessStatusCode();
        var user = await response.Content.ReadFromJsonAsync<UserDto>();
        return user!.Id;
    }

    // Straight into the database, so the test doesn't depend on today's date and the notice rules in Create.
    private async Task InsertRequestAsync(Guid userId, DateOnly from, DateOnly to, string status)
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            insert into holiday_requests (id, user_id, account, from_date, to_date, hours, status)
            values (gen_random_uuid(), @user, 'weeks_1_5', @from, @to, 37, @status)
            """, connection);
        command.Parameters.AddWithValue("user", userId);
        command.Parameters.AddWithValue("from", from);
        command.Parameters.AddWithValue("to", to);
        command.Parameters.AddWithValue("status", status);
        await command.ExecuteNonQueryAsync();
    }
}