using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Core;
using Npgsql;
using Xunit;

namespace Tests;

// Transfer of unused holiday: employees ask, accounting decides.
// POST/GET /api/transfer-requests, POST /api/transfer-requests/{id}/approve and /deny
public class TransferRequestTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private static readonly Guid AnnaId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid BoId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid CarlaId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    // The same "today" as the controller. The two deadlines depend on it, so the tests that reach
    // a deadline check the expected result for today's date.
    private static DateOnly Today => DanishDate.Today;
    private static bool Weeks1To5IsOpen => Today < new DateOnly(Today.Year, 12, 31);
    private static bool Week6IsOpen => Today < new DateOnly(Today.Year, 9, 30);

    // ---------- Employee: create ----------

    [Fact]
    public async Task Employee_can_request_transfer_from_weeks_1_to_5()
    {
        await ResetAsync(maxTransferDays: 5);

        using var client = fixture.CreateAuthenticatedClient("employee", AnnaId);
        var response = await client.PostAsJsonAsync("/api/transfer-requests", new CreateTransferRequestDto("weeks_1_5", 10m));

        // On 31 December the window for weeks 1-5 is closed.
        Assert.Equal(Weeks1To5IsOpen ? HttpStatusCode.Created : HttpStatusCode.BadRequest, response.StatusCode);
        if (!Weeks1To5IsOpen) return;

        var body = await response.Content.ReadFromJsonAsync<TransferRequestDto>();
        Assert.Equal("pending", body!.Status);
        Assert.Equal(10m, body.Hours);
        Assert.Equal("Anna Test", body.EmployeeName);
        Assert.Equal(new DateOnly(Today.Year, 12, 31), body.ExpiresOn);
        Assert.Equal(1L, await CountAsync(AnnaId, "weeks_1_5"));
    }

    [Fact]
    public async Task Weeks_1_to_5_up_to_the_maximum_is_accepted()
    {
        await ResetAsync(maxTransferDays: 1);
        if (!Weeks1To5IsOpen) return;

        // Anna has no work schedule, so a day is 7.4 hours.
        using var client = fixture.CreateAuthenticatedClient("employee", AnnaId);
        var response = await client.PostAsJsonAsync("/api/transfer-requests", new CreateTransferRequestDto("weeks_1_5", 7.4m));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Weeks_1_to_5_over_the_maximum_returns_400()
    {
        await ResetAsync(maxTransferDays: 1);

        using var client = fixture.CreateAuthenticatedClient("employee", AnnaId);
        var response = await client.PostAsJsonAsync("/api/transfer-requests", new CreateTransferRequestDto("weeks_1_5", 8m));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0L, await CountAsync(AnnaId, "weeks_1_5"));
    }

    [Fact]
    public async Task Week_6_has_no_maximum_but_must_be_requested_before_30_September()
    {
        // The maximum is 1 day (7.4 hours), and week 6 ignores it.
        await ResetAsync(maxTransferDays: 1);

        using var client = fixture.CreateAuthenticatedClient("employee", AnnaId);
        var response = await client.PostAsJsonAsync("/api/transfer-requests", new CreateTransferRequestDto("week_6", 10m));

        Assert.Equal(Week6IsOpen ? HttpStatusCode.Created : HttpStatusCode.BadRequest, response.StatusCode);
        if (!Week6IsOpen) return;

        var body = await response.Content.ReadFromJsonAsync<TransferRequestDto>();
        var april30 = new DateOnly(Today.Year, 4, 30);
        Assert.Equal(Today <= april30 ? april30 : april30.AddYears(1), body!.ExpiresOn);
    }

    [Fact]
    public async Task Transfer_is_rejected_when_the_rule_is_off()
    {
        await ResetAsync(maxTransferDays: 0);

        using var client = fixture.CreateAuthenticatedClient("employee", AnnaId);
        var response = await client.PostAsJsonAsync("/api/transfer-requests", new CreateTransferRequestDto("weeks_1_5", 5m));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("not turned on", await response.Content.ReadAsStringAsync());
        Assert.Equal(0L, await CountAsync(AnnaId, "weeks_1_5"));
    }

    [Theory]
    [InlineData("weeks_1_5")]
    [InlineData("week_6")]
    public async Task More_hours_than_available_returns_400(string account)
    {
        await ResetAsync(maxTransferDays: 5);

        using var client = fixture.CreateAuthenticatedClient("employee", AnnaId);
        var response = await client.PostAsJsonAsync("/api/transfer-requests", new CreateTransferRequestDto(account, 5000m));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("available", await response.Content.ReadAsStringAsync());
        Assert.Equal(0L, await CountAsync(AnnaId, account));
    }

    [Theory]
    [InlineData("holiday", 5)]
    [InlineData("weeks_1_5", 0)]
    [InlineData("weeks_1_5", -5)]
    public async Task Unknown_account_or_hours_not_above_zero_returns_400(string account, int hours)
    {
        await ResetAsync(maxTransferDays: 5);

        using var client = fixture.CreateAuthenticatedClient("employee", AnnaId);
        var response = await client.PostAsJsonAsync("/api/transfer-requests", new CreateTransferRequestDto(account, hours));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0L, await CountAsync(AnnaId, account));
    }

    [Fact]
    public async Task Second_request_for_the_same_account_while_one_is_pending_returns_409()
    {
        await ResetAsync(maxTransferDays: 5);
        if (!Weeks1To5IsOpen) return;
        await InsertTransferAsync(AnnaId, "weeks_1_5", "pending");

        using var client = fixture.CreateAuthenticatedClient("employee", AnnaId);
        var response = await client.PostAsJsonAsync("/api/transfer-requests", new CreateTransferRequestDto("weeks_1_5", 5m));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(1L, await CountAsync(AnnaId, "weeks_1_5"));
    }

    [Fact]
    public async Task Employee_can_ask_again_after_a_decision()
    {
        await ResetAsync(maxTransferDays: 5);
        if (!Weeks1To5IsOpen) return;
        await InsertTransferAsync(AnnaId, "weeks_1_5", "denied");

        using var client = fixture.CreateAuthenticatedClient("employee", AnnaId);
        var response = await client.PostAsJsonAsync("/api/transfer-requests", new CreateTransferRequestDto("weeks_1_5", 5m));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(2L, await CountAsync(AnnaId, "weeks_1_5"));
    }

    [Fact]
public async Task Custom_transfer_deadline_is_enforced()
{
    await ResetAsync(maxTransferDays: 5);

    await ExecuteAsync("""
        insert into holiday_rules (key, value, valid_from)
        values ('weeks_1_5_transfer_deadline_month', 1, @today);
        """, ("today", Today));

    try
    {
        using var client = fixture.CreateAuthenticatedClient("employee", AnnaId);

        var response = await client.PostAsJsonAsync(
            "/api/transfer-requests",
            new CreateTransferRequestDto("weeks_1_5", 5m));

        var deadline = new DateOnly(Today.Year, 1, 31);

        Assert.Equal(
            Today < deadline
                ? HttpStatusCode.Created
                : HttpStatusCode.BadRequest,
            response.StatusCode);

        if (Today >= deadline)
            Assert.Contains("must be transferred before",
                await response.Content.ReadAsStringAsync());
    }
    finally
    {
        await ExecuteAsync("""
            delete from holiday_rules
            where key = 'weeks_1_5_transfer_deadline_month'
            and valid_from = @today;
            """, ("today", Today));
    }
}

[Fact]
public async Task Custom_week_6_deadline_is_enforced()
{
    await ResetAsync(maxTransferDays: 5);

    await ExecuteAsync("""
        insert into holiday_rules (key, value, valid_from)
        values ('week_6_transfer_deadline_month', 12, @today);
        """, ("today", Today));

    try
    {
        using var client = fixture.CreateAuthenticatedClient("employee", AnnaId);

        var response = await client.PostAsJsonAsync(
            "/api/transfer-requests",
            new CreateTransferRequestDto("week_6", 5m));

        Assert.Equal(
            Weeks1To5IsOpen
                ? HttpStatusCode.Created
                : HttpStatusCode.BadRequest,
            response.StatusCode);
    }
    finally
    {
        await ExecuteAsync("""
            delete from holiday_rules
            where key = 'week_6_transfer_deadline_month'
            and valid_from = @today;
            """, ("today", Today));
    }
}

[Fact]
public async Task Future_transfer_deadline_does_not_apply_yet()
{
    await ResetAsync(maxTransferDays: 5);

    var tomorrow = Today.AddDays(1);

    await ExecuteAsync("""
        insert into holiday_rules (key, value, valid_from)
        values ('weeks_1_5_transfer_deadline_month', 1, @tomorrow);
        """, ("tomorrow", tomorrow));

    try
    {
        using var client = fixture.CreateAuthenticatedClient("employee", AnnaId);

        var response = await client.PostAsJsonAsync(
            "/api/transfer-requests",
            new CreateTransferRequestDto("weeks_1_5", 5m));

        Assert.Equal(
            Weeks1To5IsOpen
                ? HttpStatusCode.Created
                : HttpStatusCode.BadRequest,
            response.StatusCode);
    }
    finally
    {
        await ExecuteAsync("""
            delete from holiday_rules
            where key = 'weeks_1_5_transfer_deadline_month'
            and valid_from = @tomorrow;
            """, ("tomorrow", tomorrow));
    }
    }
    // ---------- Employee: own requests ----------

    [Fact]
    public async Task Mine_returns_only_own_requests_newest_first()
    {
        await ResetAsync(maxTransferDays: 5);
        var older = await InsertTransferAsync(AnnaId, "weeks_1_5", "pending", createdAt: DateTime.UtcNow.AddMinutes(-10));
        var newer = await InsertTransferAsync(AnnaId, "week_6", "denied", createdAt: DateTime.UtcNow.AddMinutes(-1));
        await InsertTransferAsync(BoId, "weeks_1_5", "pending");

        using var client = fixture.CreateAuthenticatedClient("employee", AnnaId);
        var response = await client.GetAsync("/api/transfer-requests/mine");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var list = await response.Content.ReadFromJsonAsync<List<TransferRequestDto>>();
        Assert.Equal(new[] { newer, older }, list!.Select(r => r.Id));
    }

    // ---------- Accounting: access ----------

    [Fact]
    public async Task Employee_cannot_list_transfer_requests()
    {
        await ResetAsync(maxTransferDays: 5);

        using var client = fixture.CreateAuthenticatedClient("employee", AnnaId);
        var response = await client.GetAsync("/api/transfer-requests?status=pending");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("approve")]
    [InlineData("deny")]
    public async Task Employee_cannot_decide_a_transfer_request(string action)
    {
        await ResetAsync(maxTransferDays: 5);
        var id = await InsertTransferAsync(BoId, "weeks_1_5", "pending");

        using var client = fixture.CreateAuthenticatedClient("employee", AnnaId);
        var response = await client.PostAsync($"/api/transfer-requests/{id}/{action}", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("pending", (await GetDecisionAsync(id)).Status);
    }

    // ---------- Accounting: list ----------

    [Fact]
    public async Task Pending_list_has_pending_requests_oldest_first()
    {
        await ResetAsync(maxTransferDays: 5);
        var bo = await InsertTransferAsync(BoId, "weeks_1_5", "pending", createdAt: DateTime.UtcNow.AddMinutes(-5));
        var anna = await InsertTransferAsync(AnnaId, "weeks_1_5", "pending", createdAt: DateTime.UtcNow.AddMinutes(-10));
        await InsertTransferAsync(AnnaId, "week_6", "approved");

        using var client = fixture.CreateAuthenticatedClient("accounting", CarlaId);
        var response = await client.GetAsync("/api/transfer-requests?status=pending");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var list = await response.Content.ReadFromJsonAsync<List<TransferRequestDto>>();
        Assert.Equal(new[] { anna, bo }, list!.Select(r => r.Id));
        Assert.Equal("Anna Test", list![0].EmployeeName);
    }

    [Fact]
    public async Task Handled_list_has_approved_and_denied_latest_decision_first()
    {
        await ResetAsync(maxTransferDays: 5);
        var approved = await InsertTransferAsync(AnnaId, "weeks_1_5", "approved", decidedAt: DateTime.UtcNow.AddMinutes(-10));
        var denied = await InsertTransferAsync(BoId, "weeks_1_5", "denied", decidedAt: DateTime.UtcNow.AddMinutes(-1));
        await InsertTransferAsync(AnnaId, "week_6", "pending");

        using var client = fixture.CreateAuthenticatedClient("accounting", CarlaId);
        var response = await client.GetAsync("/api/transfer-requests?status=handled");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var list = await response.Content.ReadFromJsonAsync<List<TransferRequestDto>>();
        Assert.Equal(new[] { denied, approved }, list!.Select(r => r.Id));
    }

    [Theory]
    [InlineData("other")]
    [InlineData("")]
    public async Task List_with_an_unknown_status_returns_400(string status)
    {
        await ResetAsync(maxTransferDays: 5);

        using var client = fixture.CreateAuthenticatedClient("accounting", CarlaId);
        var response = await client.GetAsync($"/api/transfer-requests?status={status}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---------- Accounting: decide ----------

    [Fact]
    public async Task Accounting_can_approve_a_pending_request()
    {
        await ResetAsync(maxTransferDays: 5);
        var id = await InsertTransferAsync(AnnaId, "weeks_1_5", "pending");

        using var client = fixture.CreateAuthenticatedClient("accounting", CarlaId);
        var response = await client.PostAsync($"/api/transfer-requests/{id}/approve", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var decision = await GetDecisionAsync(id);
        Assert.Equal("approved", decision.Status);
        Assert.Equal(CarlaId, decision.DecidedBy);
    }

    [Fact]
    public async Task Accounting_can_deny_with_a_reason()
    {
        await ResetAsync(maxTransferDays: 5);
        var id = await InsertTransferAsync(AnnaId, "weeks_1_5", "pending");

        using var client = fixture.CreateAuthenticatedClient("accounting", CarlaId);
        var response = await client.PostAsJsonAsync($"/api/transfer-requests/{id}/deny", new DenyRequestDto("  Too busy in December  "));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var decision = await GetDecisionAsync(id);
        Assert.Equal("denied", decision.Status);
        Assert.Equal(CarlaId, decision.DecidedBy);
        Assert.Equal("Too busy in December", decision.Comment);
    }

    [Fact]
    public async Task Accounting_can_deny_without_a_reason()
    {
        await ResetAsync(maxTransferDays: 5);
        var id = await InsertTransferAsync(AnnaId, "weeks_1_5", "pending");

        using var client = fixture.CreateAuthenticatedClient("accounting", CarlaId);
        var response = await client.PostAsync($"/api/transfer-requests/{id}/deny", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var decision = await GetDecisionAsync(id);
        Assert.Equal("denied", decision.Status);
        Assert.Null(decision.Comment);
    }

    [Fact]
    public async Task Reason_of_501_characters_returns_400_and_the_request_stays_pending()
    {
        await ResetAsync(maxTransferDays: 5);
        var id = await InsertTransferAsync(AnnaId, "weeks_1_5", "pending");

        using var client = fixture.CreateAuthenticatedClient("accounting", CarlaId);
        var response = await client.PostAsJsonAsync($"/api/transfer-requests/{id}/deny", new DenyRequestDto(new string('x', 501)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("pending", (await GetDecisionAsync(id)).Status);
    }

    [Fact]
    public async Task Reason_of_exactly_500_characters_is_accepted()
    {
        await ResetAsync(maxTransferDays: 5);
        var id = await InsertTransferAsync(AnnaId, "weeks_1_5", "pending");

        using var client = fixture.CreateAuthenticatedClient("accounting", CarlaId);
        var response = await client.PostAsJsonAsync($"/api/transfer-requests/{id}/deny", new DenyRequestDto(new string('x', 500)));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Theory]
    [InlineData("approve")]
    [InlineData("deny")]
    public async Task Request_that_is_already_decided_returns_409(string action)
    {
        await ResetAsync(maxTransferDays: 5);
        var id = await InsertTransferAsync(AnnaId, "weeks_1_5", "approved");

        using var client = fixture.CreateAuthenticatedClient("accounting", CarlaId);
        var response = await client.PostAsync($"/api/transfer-requests/{id}/{action}", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("approved", (await GetDecisionAsync(id)).Status);
    }

    [Theory]
    [InlineData("approve")]
    [InlineData("deny")]
    public async Task Unknown_id_returns_404(string action)
    {
        await ResetAsync(maxTransferDays: 5);

        using var client = fixture.CreateAuthenticatedClient("accounting", CarlaId);
        var response = await client.PostAsync($"/api/transfer-requests/{Guid.NewGuid()}/{action}", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---------- Helpers ----------

    // Seeds the three users (once), clears all transfer requests and sets the transfer maximum.
    // Every test starts from this, so the tests don't depend on each other.
    private async Task ResetAsync(decimal maxTransferDays)
    {
        await ExecuteAsync("""
            insert into users (id, email, password_hash, full_name, role, employment_start) values
                ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'anna@test.dk', 'x', 'Anna Test', 'employee', '2024-01-01'),
                ('bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', 'bo@test.dk', 'x', 'Bo Test', 'employee', '2024-01-01'),
                ('cccccccc-cccc-cccc-cccc-cccccccccccc', 'carla@test.dk', 'x', 'Carla Test', 'accounting', '2024-01-01')
            on conflict (id) do nothing;

            delete from transfer_requests;

            insert into holiday_rules (key, value, valid_from) values ('max_transfer_days', @max, '2021-01-01')
            on conflict (key, valid_from) do update set value = excluded.value;
            """, ("max", maxTransferDays));
    }

    private async Task<Guid> InsertTransferAsync(Guid userId, string account, string status,
        DateTime? createdAt = null, DateTime? decidedAt = null)
    {
        var id = Guid.NewGuid();
        var decided = status != "pending";
        await ExecuteAsync("""
            insert into transfer_requests (id, requested_by, account, hours, expires_on, status, decided_by, decided_at, created_at)
            values (@id, @userId, @account, 10, '2099-12-31', @status, @decidedBy, @decidedAt, @createdAt);
            """,
            ("id", id), ("userId", userId), ("account", account), ("status", status),
            ("decidedBy", decided ? CarlaId : null),
            ("decidedAt", decided ? decidedAt ?? DateTime.UtcNow : null),
            ("createdAt", createdAt ?? DateTime.UtcNow));
        return id;
    }

    private async Task<long> CountAsync(Guid userId, string account)
    {
        await using var conn = new NpgsqlConnection(fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "select count(*) from transfer_requests where requested_by = @userId and account = @account";
        cmd.Parameters.AddWithValue("userId", userId);
        cmd.Parameters.AddWithValue("account", account);
        return (long)(await cmd.ExecuteScalarAsync())!;
    }

    private async Task<(string Status, Guid? DecidedBy, string? Comment)> GetDecisionAsync(Guid id)
    {
        await using var conn = new NpgsqlConnection(fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "select status, decided_by, decision_comment from transfer_requests where id = @id";
        cmd.Parameters.AddWithValue("id", id);
        await using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();
        return (reader.GetString(0),
            reader.IsDBNull(1) ? null : reader.GetGuid(1),
            reader.IsDBNull(2) ? null : reader.GetString(2));
    }

    private async Task ExecuteAsync(string sql, params (string Name, object? Value)[] parameters)
    {
        await using var conn = new NpgsqlConnection(fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in parameters)
            cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync();
    }
    [Theory]
    [InlineData(37, 7, HttpStatusCode.BadRequest)]
    [InlineData(30, 7, HttpStatusCode.Created)]
    [InlineData(30, 8, HttpStatusCode.BadRequest)]
    public async Task Employee_cannot_exceed_cumulative_transfer_limit(
        int firstHours, int secondHours, HttpStatusCode expected)
    {
        await ResetAsync(maxTransferDays: 5);
        if (!Weeks1To5IsOpen) return;

        using var employee =
            fixture.CreateAuthenticatedClient("employee", AnnaId);

        using var accounting =
            fixture.CreateAuthenticatedClient("accounting", CarlaId);

        var first = await employee.PostAsJsonAsync(
            "/api/transfer-requests",
            new CreateTransferRequestDto("weeks_1_5", firstHours));

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var request = await first.Content
            .ReadFromJsonAsync<TransferRequestDto>();

        var approval = await accounting.PostAsync(
            $"/api/transfer-requests/{request!.Id}/approve", null);

        Assert.Equal(HttpStatusCode.NoContent, approval.StatusCode);

        var second = await employee.PostAsJsonAsync(
            "/api/transfer-requests",
            new CreateTransferRequestDto("weeks_1_5", secondHours));

        Assert.Equal(expected, second.StatusCode);
    }
}