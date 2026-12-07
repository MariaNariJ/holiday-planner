using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Dtos;
using Npgsql;
using Xunit;

namespace Tests;

public class LiabilityEndpointTests(ApiFixture fixture) : IClassFixture<ApiFixture>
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

    [Theory]
    [InlineData("accounting")]
    [InlineData("system_owner")]
    public async Task Accounting_and_the_system_owner_see_every_employees_remaining_hours(string role)
    {
        var first = await CreateEmployeeAsync();
        var second = await CreateEmployeeAsync();
        using var client = fixture.CreateAuthenticatedClient(role);

        var liability = await client.GetFromJsonAsync<LiabilityDto>("/api/liability?date=2026-09-30");

        // One month full time: 2.08 days × 7.4 h = 15.39 h. Week 6 can't be used before 1 May.
        foreach (var id in new[] { first, second })
        {
            var employee = Assert.Single(liability!.Employees, e => e.UserId == id);
            Assert.Equal(15.39m, employee.Weeks1To5Hours);
            Assert.Equal(0m, employee.Week6Hours);
        }
    }

    [Fact]
    public async Task An_employee_cannot_see_the_liability()
    {
        var id = await CreateEmployeeAsync();
        using var client = fixture.CreateAuthenticatedClient("employee", id);

        var response = await client.GetAsync("/api/liability");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task The_numbers_match_my_balance_for_the_same_date()
    {
        var id = await CreateEmployeeAsync();
        await InsertRequestAsync(id, new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 5), "approved");
        using var employee = fixture.CreateAuthenticatedClient("employee", id);
        using var accounting = fixture.CreateAuthenticatedClient("accounting");

        var mine = await employee.GetFromJsonAsync<BalanceDto>("/api/me/balance?date=2027-06-30");
        var liability = await accounting.GetFromJsonAsync<LiabilityDto>("/api/liability?date=2027-06-30");

        var row = Assert.Single(liability!.Employees, e => e.UserId == id);
        Assert.Equal(mine!.Weeks1To5.Available, row.Weeks1To5Hours);
        Assert.Equal(mine.Week6.Available, row.Week6Hours);
        // 10 months earned (153.92 h) minus the approved week (37 h), so the match isn't just zeros.
        Assert.Equal(116.92m, row.Weeks1To5Hours);
    }

    [Fact]
    public async Task The_company_total_is_every_employee_added_up()
    {
        await CreateEmployeeAsync();
        await CreateEmployeeAsync();
        using var client = fixture.CreateAuthenticatedClient("accounting");

        var liability = await client.GetFromJsonAsync<LiabilityDto>("/api/liability?date=2026-09-30");

        Assert.True(liability!.Employees.Count >= 2);
        Assert.Equal(liability.Employees.Sum(e => e.Weeks1To5Hours), liability.TotalWeeks1To5Hours);
        Assert.Equal(liability.Employees.Sum(e => e.Week6Hours), liability.TotalWeek6Hours);
        Assert.True(liability.TotalWeeks1To5Hours >= 2 * 15.39m);
    }

    [Fact]
    public async Task A_chosen_date_changes_the_numbers_and_today_is_the_default()
    {
        var id = await CreateEmployeeAsync();
        using var client = fixture.CreateAuthenticatedClient("accounting");

        var earlier = await client.GetFromJsonAsync<LiabilityDto>("/api/liability?date=2026-09-30");
        var later = await client.GetFromJsonAsync<LiabilityDto>("/api/liability?date=2026-10-31");
        var today = await client.GetFromJsonAsync<LiabilityDto>("/api/liability");

        Assert.Equal(new DateOnly(2026, 9, 30), earlier!.Date);
        Assert.True(Weeks1To5Hours(later!, id) > Weeks1To5Hours(earlier, id));

        // Danish today can be a day away from UTC today.
        var utcToday = DateOnly.FromDateTime(DateTime.UtcNow);
        Assert.InRange(today!.Date, utcToday.AddDays(-1), utcToday.AddDays(1));
    }

    [Fact]
    public async Task The_response_has_hours_only_and_no_money()
    {
        await CreateEmployeeAsync();
        using var client = fixture.CreateAuthenticatedClient("accounting");

        var json = await client.GetStringAsync("/api/liability?date=2026-09-30");
        using var document = JsonDocument.Parse(json);

        var company = document.RootElement.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal);
        Assert.Equal(["date", "employees", "totalWeek6Hours", "totalWeeks1To5Hours"], company);

        var employee = document.RootElement.GetProperty("employees")[0].EnumerateObject()
            .Select(p => p.Name).Order(StringComparer.Ordinal);
        Assert.Equal(["fullName", "userId", "week6Hours", "weeks1To5Hours"], employee);
    }
    
    // Accounting and the system owner log in with separate accounts
    [Fact]
    public async Task Only_employees_are_counted()
    {
        var employee = await CreateEmployeeAsync();
        var accountant = await CreateEmployeeAsync("accounting");
        var systemOwner = await InsertSystemOwnerAsync();
        using var client = fixture.CreateAuthenticatedClient("accounting");

        var liability = await client.GetFromJsonAsync<LiabilityDto>("/api/liability?date=2026-09-30");

        Assert.Contains(liability!.Employees, e => e.UserId == employee);
        Assert.DoesNotContain(liability.Employees, e => e.UserId == accountant);
        Assert.DoesNotContain(liability.Employees, e => e.UserId == systemOwner);
    }

    // Straight into the database: the system owner is an admin account without a real schedule.
    private async Task<Guid> InsertSystemOwnerAsync()
    {
        var id = Guid.NewGuid();
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            insert into users (id, email, password_hash, full_name, role, employment_start)
            values (@id, @email, 'not-a-real-hash', 'Admin Person', 'system_owner', '2026-09-01')
            """, connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("email", $"{id}@test.dk");
        await command.ExecuteNonQueryAsync();
        return id;
    }

    private static decimal Weeks1To5Hours(LiabilityDto liability, Guid id) =>
        liability.Employees.Single(e => e.UserId == id).Weeks1To5Hours;

    // A new employee every time, so tests don't share holiday requests.
    private async Task<Guid> CreateEmployeeAsync(string role = "employee")
    {
        using var owner = fixture.CreateAuthenticatedClient("system_owner");
        var response = await owner.PostAsJsonAsync("/api/users", new
        {
            fullName = "Liability Person",
            email = $"{Guid.NewGuid()}@test.dk",
            role,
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