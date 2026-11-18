using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Npgsql;

namespace Tests;

// Own class (and so its own database) so these tests can't disturb the exact-count tests in other classes.
public class ApprovalsDenyReasonTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    // The user inside the token from fixture.CreateAuthenticatedClient(...)
    private static readonly Guid AccountingUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task Deny_with_reason_stores_it_and_returns_it_in_the_handled_list()
    {
        var id = await InsertPendingRequestAsync();
        using var client = fixture.CreateAuthenticatedClient("accounting");

        var response = await client.PostAsJsonAsync(
            $"/api/approvals/{id}/deny",
            new DenyRequestDto("Too many people are on holiday that week."));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var denied = Assert.Single(await GetHandledAsync(client), r => r.Id == id);
        Assert.Equal("denied", denied.Status);
        Assert.Equal("Too many people are on holiday that week.", denied.DecisionComment);
    }

    [Fact]
    public async Task Deny_without_a_body_still_works_and_has_no_reason()
    {
        var id = await InsertPendingRequestAsync();
        using var client = fixture.CreateAuthenticatedClient("accounting");

        var response = await client.PostAsync($"/api/approvals/{id}/deny", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var denied = Assert.Single(await GetHandledAsync(client), r => r.Id == id);
        Assert.Equal("denied", denied.Status);
        Assert.Null(denied.DecisionComment);
    }

    [Theory]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("  Too busy  ", "Too busy")]
    public async Task Deny_trims_the_reason_and_treats_a_blank_reason_as_no_reason(string comment, string? expected)
    {
        var id = await InsertPendingRequestAsync();
        using var client = fixture.CreateAuthenticatedClient("accounting");

        var response = await client.PostAsJsonAsync($"/api/approvals/{id}/deny", new DenyRequestDto(comment));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var denied = Assert.Single(await GetHandledAsync(client), r => r.Id == id);
        Assert.Equal(expected, denied.DecisionComment);
    }

    [Fact]
    public async Task Deny_accepts_a_reason_of_exactly_500_characters()
    {
        var id = await InsertPendingRequestAsync();
        using var client = fixture.CreateAuthenticatedClient("accounting");
        var reason = new string('x', 500);

        var response = await client.PostAsJsonAsync($"/api/approvals/{id}/deny", new DenyRequestDto(reason));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var denied = Assert.Single(await GetHandledAsync(client), r => r.Id == id);
        Assert.Equal(reason, denied.DecisionComment);
    }

    [Fact]
    public async Task Deny_with_a_reason_over_500_characters_is_rejected_and_the_request_stays_pending()
    {
        var id = await InsertPendingRequestAsync();
        using var client = fixture.CreateAuthenticatedClient("accounting");

        var response = await client.PostAsJsonAsync(
            $"/api/approvals/{id}/deny",
            new DenyRequestDto(new string('x', 501)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain(await GetHandledAsync(client), r => r.Id == id);

        var pendingResponse = await client.GetAsync("/api/approvals");
        var pending = await pendingResponse.Content.ReadFromJsonAsync<List<ApprovalDto>>();
        Assert.NotNull(pending);
        Assert.Contains(pending, r => r.Id == id);
    }

    [Fact]
    public async Task Approve_has_no_reason()
    {
        var id = await InsertPendingRequestAsync();
        using var client = fixture.CreateAuthenticatedClient("accounting");

        var response = await client.PostAsync($"/api/approvals/{id}/approve", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var approved = Assert.Single(await GetHandledAsync(client), r => r.Id == id);
        Assert.Equal("approved", approved.Status);
        Assert.Null(approved.DecisionComment);
    }

    [Fact]
    public async Task Employee_sees_the_reason_on_their_own_denied_request()
    {
        // The request belongs to the user inside the test token, so "mine" returns it.
        var id = await InsertPendingRequestAsync(AccountingUserId);
        using var accounting = fixture.CreateAuthenticatedClient("accounting");
        await accounting.PostAsJsonAsync($"/api/approvals/{id}/deny", new DenyRequestDto("Not enough hours left."));

        using var employee = fixture.CreateAuthenticatedClient("employee");
        var response = await employee.GetAsync("/api/holiday-requests/mine");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var mine = await response.Content.ReadFromJsonAsync<List<HolidayRequestDto>>();
        Assert.NotNull(mine);
        var request = Assert.Single(mine, r => r.Id == id);
        Assert.Equal("denied", request.Status);
        Assert.Equal("Not enough hours left.", request.DecisionComment);
    }

    private static async Task<List<ApprovalDto>> GetHandledAsync(HttpClient client)
    {
        var response = await client.GetAsync("/api/approvals?status=handled");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<List<ApprovalDto>>();
        Assert.NotNull(result);
        return result;
    }

    // Inserts a pending request and returns its id. Without ownerId, a new employee owns it.
    private async Task<Guid> InsertPendingRequestAsync(Guid? ownerId = null)
    {
        var owner = ownerId ?? Guid.NewGuid();
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();

        // Deciding a request stores who decided it (decided_by is a foreign key), so that user must exist.
        await EnsureUserAsync(connection, AccountingUserId, "accounting@test.dk", "Test Accounting", "accounting");
        await EnsureUserAsync(connection, owner, $"{owner}@test.dk", "Anna Test", "employee");

        await using var command = new NpgsqlCommand(
            """
            insert into holiday_requests (user_id, account, from_date, to_date, hours, status)
            values (@userId, 'weeks_1_5', '2027-03-01', '2027-03-03', 22.5, 'pending')
            returning id
            """, connection);
        command.Parameters.AddWithValue("userId", owner);
        return (Guid)(await command.ExecuteScalarAsync())!;
    }

    private static async Task EnsureUserAsync(
        NpgsqlConnection connection, Guid id, string email, string fullName, string role)
    {
        await using var command = new NpgsqlCommand(
            """
            insert into users (id, email, password_hash, full_name, role, employment_start)
            values (@id, @email, 'not-a-real-hash', @fullName, @role, '2020-01-01')
            on conflict do nothing
            """, connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("email", email);
        command.Parameters.AddWithValue("fullName", fullName);
        command.Parameters.AddWithValue("role", role);
        await command.ExecuteNonQueryAsync();
    }
}