using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Npgsql;
using Tests;
using Xunit;
using System.Text.Json;

public class UsersEndpointTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    // Business Esbjerg's normal week: 37 hours
    private static readonly object FullWeek = new
    {
        monday = new { from = "08:00", to = "15:30" },
        tuesday = new { from = "08:00", to = "15:30" },
        wednesday = new { from = "08:00", to = "15:30" },
        thursday = new { from = "08:00", to = "15:30" },
        friday = new { from = "08:00", to = "15:00" },
    };

    // A valid body; each test only changes what it is about. A new email every time, so tests don't collide.
    private static object NewUser(string? email = null, string role = "employee", object? schedule = null) => new
    {
        fullName = "Test Person",
        email = email ?? $"{Guid.NewGuid()}@businessesbjerg.com",
        role,
        employmentStart = "2026-01-05",
        temporaryPassword = "long-enough-pw",
        schedule = schedule ?? FullWeek,
    };

    [Fact]
    public async Task The_system_owner_creates_a_user_with_a_first_schedule()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.PostAsJsonAsync("/api/users", NewUser());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var user = await response.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(user);
        Assert.Equal(37m, user.WeeklyHours);

        // The schedule was saved too and starts on the employment date
        var periods = await client.GetFromJsonAsync<List<WorkScheduleDto>>($"/api/users/{user.Id}/work-schedules");
        var period = Assert.Single(periods!);
        Assert.Equal(new DateOnly(2026, 1, 5), period.ValidFrom);
    }
    
    // 07:45-15:20 is 7.5833 h a day. The weekly total is rounded once: 37.92, not 5 x 7.58 = 37.90
    [Fact]
    public async Task The_weekly_hours_are_rounded_once_on_the_weekly_total()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");
        var oddDay = new { from = "07:45", to = "15:20" };
        var schedule = new { monday = oddDay, tuesday = oddDay, wednesday = oddDay, thursday = oddDay, friday = oddDay };

        var response = await client.PostAsJsonAsync("/api/users", NewUser(schedule: schedule));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var user = await response.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(user);
        Assert.Equal(37.92m, user.WeeklyHours);
    }

    [Fact]
    public async Task The_new_user_can_log_in_with_the_temporary_password()
    {
        using var owner = fixture.CreateAuthenticatedClient("system_owner");
        var email = $"{Guid.NewGuid()}@businessesbjerg.com";
        await owner.PostAsJsonAsync("/api/users", NewUser(email));

        using var anonymous = fixture.Factory.CreateClient();
        var login = await anonymous.PostAsJsonAsync("/api/auth/login", new { email, password = "long-enough-pw" });

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }
    
    // An account made by the system owner must choose its own password at first login
    [Fact]
    public async Task A_new_user_must_change_the_temporary_password()
    {
        using var owner = fixture.CreateAuthenticatedClient("system_owner");
        var email = $"{Guid.NewGuid()}@businessesbjerg.com";
        await owner.PostAsJsonAsync("/api/users", NewUser(email));

        using var anonymous = fixture.Factory.CreateClient();
        var login = await anonymous.PostAsJsonAsync("/api/auth/login", new { email, password = "long-enough-pw" });

        var body = await login.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("user").GetProperty("mustChangePassword").GetBoolean());
    }

    [Fact]
    public async Task An_email_that_is_already_used_gives_409_even_with_other_capitals()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");
        var email = $"{Guid.NewGuid()}@businessesbjerg.com";
        await client.PostAsJsonAsync("/api/users", NewUser(email));

        var response = await client.PostAsJsonAsync("/api/users", NewUser(email.ToUpperInvariant()));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // The only test in this class that creates an accountant, so the first one always succeeds
    [Fact]
    public async Task A_second_accountant_gives_409()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var first = await client.PostAsJsonAsync("/api/users", NewUser(role: "accounting"));
        var second = await client.PostAsJsonAsync("/api/users", NewUser(role: "accounting"));

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task A_system_owner_cannot_be_created_through_the_api()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.PostAsJsonAsync("/api/users", NewUser(role: "system_owner"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task An_invalid_schedule_gives_400_and_no_user_is_created()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");
        var email = $"{Guid.NewGuid()}@businessesbjerg.com";
        var schedule = new { monday = new { from = "15:30", to = "08:00" } };

        var response = await client.PostAsJsonAsync("/api/users", NewUser(email, schedule: schedule));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var users = await client.GetFromJsonAsync<List<UserDto>>("/api/users");
        Assert.DoesNotContain(users!, u => u.Email == email);
    }

    [Fact]
    public async Task A_schedule_without_working_days_gives_400()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.PostAsJsonAsync("/api/users", NewUser(schedule: new { }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("accounting")]
    [InlineData("employee")]
    public async Task Only_the_system_owner_can_create_users(string role)
    {
        using var client = fixture.CreateAuthenticatedClient(role);

        var response = await client.PostAsJsonAsync("/api/users", NewUser());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Creating_a_user_without_a_token_gives_401()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/users", NewUser());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Accounting_can_read_the_list_but_the_system_owner_is_not_in_it()
    {
        await InsertSystemOwnerAsync();
        using var owner = fixture.CreateAuthenticatedClient("system_owner");
        var email = $"{Guid.NewGuid()}@businessesbjerg.com";
        await owner.PostAsJsonAsync("/api/users", NewUser(email));
        using var accounting = fixture.CreateAuthenticatedClient("accounting");

        var users = await accounting.GetFromJsonAsync<List<UserDto>>("/api/users");

        Assert.Contains(users!, u => u.Email == email);
        Assert.DoesNotContain(users!, u => u.Role == "system_owner");
    }

    [Fact]
    public async Task An_employee_cannot_read_the_list()
    {
        using var client = fixture.CreateAuthenticatedClient("employee");

        var response = await client.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // The test database starts empty; this adds the one system owner straight in SQL
    private async Task InsertSystemOwnerAsync()
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            insert into users (email, password_hash, full_name, role, employment_start)
            values ('owner-test@businessesbjerg.com', 'not-a-real-hash', 'Test Owner', 'system_owner', '2020-01-01')
            """, connection);
        await command.ExecuteNonQueryAsync();
    }
    [Theory]
    [InlineData("employee@example.com")]
    [InlineData("employee@businessesbjerg.dk")]
    public async Task An_invalid_email_domain_is_rejected(string email)
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.PostAsJsonAsync(
            "/api/users", NewUser(email));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Email must end with @businessesbjerg.com",
            await response.Content.ReadAsStringAsync());
    }
}