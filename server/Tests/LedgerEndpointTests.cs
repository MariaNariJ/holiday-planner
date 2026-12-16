using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Npgsql;

namespace Tests;

public class LedgerEndpointTests(ApiFixture fixture) : IClassFixture<ApiFixture>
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
    public async Task An_employee_sees_their_own_ledger_up_to_a_date()
    {
        var id = await CreateEmployeeAsync();
        using var client = fixture.CreateAuthenticatedClient("employee", id);

        var ledger = await client.GetFromJsonAsync<LedgerDto>("/api/me/ledger?to=2026-11-30");

        Assert.Equal(3, ledger!.Weeks1To5.Count); // Sep, Oct, Nov
        Assert.Equal(15.39m, ledger.Weeks1To5[0].Earned);
        Assert.Equal(46.18m, ledger.Weeks1To5[2].Balance);
        Assert.Equal(3, ledger.Week6.Count);
    }

    [Fact]
    public async Task An_approved_week_shows_as_used_and_pending_does_not()
    {
        var id = await CreateEmployeeAsync();
        await InsertRequestAsync(id, new DateOnly(2026, 10, 5), new DateOnly(2026, 10, 9), "approved");
        await InsertRequestAsync(id, new DateOnly(2026, 11, 2), new DateOnly(2026, 11, 6), "pending");
        using var client = fixture.CreateAuthenticatedClient("employee", id);

        var ledger = await client.GetFromJsonAsync<LedgerDto>("/api/me/ledger?to=2026-11-30");

        Assert.Equal(37m, ledger!.Weeks1To5[1].Used);   // October
        Assert.Equal(0m, ledger.Weeks1To5[2].Used);     // November: pending is not in the ledger
        Assert.Equal(9.18m, ledger.Weeks1To5[2].Balance);
    }

    [Theory]
    [InlineData("accounting")]
    [InlineData("system_owner")]
    public async Task Accounting_and_the_system_owner_can_see_an_employees_ledger(string role)
    {
        var id = await CreateEmployeeAsync();
        using var client = fixture.CreateAuthenticatedClient(role);

        var ledger = await client.GetFromJsonAsync<LedgerDto>($"/api/users/{id}/ledger?to=2026-11-30");

        Assert.Equal(3, ledger!.Weeks1To5.Count);
    }

    [Fact]
    public async Task An_employee_cannot_see_someone_elses_ledger()
    {
        var id = await CreateEmployeeAsync();
        using var client = fixture.CreateAuthenticatedClient("employee");

        var response = await client.GetAsync($"/api/users/{id}/ledger");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task An_unknown_user_gives_404()
    {
        using var client = fixture.CreateAuthenticatedClient("accounting");

        var response = await client.GetAsync($"/api/users/{Guid.NewGuid()}/ledger");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Without_a_token_gives_401()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.GetAsync("/api/me/ledger");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // A new employee every time, so tests don't share holiday requests.
    private async Task<Guid> CreateEmployeeAsync()
    {
        using var owner = fixture.CreateAuthenticatedClient("system_owner");
        var response = await owner.PostAsJsonAsync("/api/users", new
        {
            fullName = "Ledger Person",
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