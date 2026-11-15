using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Npgsql;

namespace Tests;

// Own class (and so its own database) so it can't disturb the exact-count test in ApprovalsTests.
// Tests here check for the ids they inserted instead of exact counts, because the tests in this
// class share one database.
public class ApprovalsHandledTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task Handled_returns_approved_and_denied_but_not_pending_or_cancelled()
    {
        var pending = await InsertRequestAsync("pending");
        var approved = await InsertRequestAsync("approved");
        var denied = await InsertRequestAsync("denied");
        var cancelled = await InsertRequestAsync("cancelled");

        using var client = fixture.CreateAuthenticatedClient("accounting");
        var response = await client.GetAsync("/api/approvals?status=handled");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<List<ApprovalDto>>();
        Assert.NotNull(result);
        Assert.Contains(result, r => r.Id == approved && r.Status == "approved" && r.EmployeeName == "Anna Test");
        Assert.Contains(result, r => r.Id == denied && r.Status == "denied");
        Assert.DoesNotContain(result, r => r.Id == pending);
        Assert.DoesNotContain(result, r => r.Id == cancelled);
        Assert.All(result, r => Assert.True(r.Status is "approved" or "denied"));
    }

    [Fact]
    public async Task Handled_is_sorted_by_decided_at_newest_first_and_includes_decided_at()
    {
        var olderDecision = new DateTime(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);
        var newerDecision = new DateTime(2026, 11, 2, 10, 0, 0, DateTimeKind.Utc);
        var older = await InsertRequestAsync("approved", olderDecision);
        var newer = await InsertRequestAsync("denied", newerDecision);

        using var client = fixture.CreateAuthenticatedClient("accounting");
        var response = await client.GetAsync("/api/approvals?status=handled");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<List<ApprovalDto>>();
        Assert.NotNull(result);

        var olderIndex = result.FindIndex(r => r.Id == older);
        var newerIndex = result.FindIndex(r => r.Id == newer);
        Assert.True(olderIndex >= 0 && newerIndex >= 0);
        Assert.True(newerIndex < olderIndex, "The most recently decided request should come first.");
        Assert.Equal(olderDecision, result[olderIndex].DecidedAt);
        Assert.Equal(newerDecision, result[newerIndex].DecidedAt);
    }

    [Fact]
    public async Task Pending_still_returns_only_pending()
    {
        var pending = await InsertRequestAsync("pending");
        var approved = await InsertRequestAsync("approved");
        var denied = await InsertRequestAsync("denied");
        var cancelled = await InsertRequestAsync("cancelled");

        using var client = fixture.CreateAuthenticatedClient("accounting");
        var response = await client.GetAsync("/api/approvals?status=pending");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<List<ApprovalDto>>();
        Assert.NotNull(result);
        Assert.Contains(result, r => r.Id == pending && r.DecidedAt is null);
        Assert.DoesNotContain(result, r => r.Id == approved);
        Assert.DoesNotContain(result, r => r.Id == denied);
        Assert.DoesNotContain(result, r => r.Id == cancelled);
        Assert.All(result, r => Assert.Equal("pending", r.Status));
    }

    [Theory]
    [InlineData("banana")]
    [InlineData("cancelled")]
    public async Task Unsupported_status_returns_bad_request(string status)
    {
        using var client = fixture.CreateAuthenticatedClient("accounting");
        var response = await client.GetAsync($"/api/approvals?status={status}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // Inserts the employee (once) and one holiday request with the given status (and decision time).
    private async Task<Guid> InsertRequestAsync(string status, DateTime? decidedAt = null)
    {
        var id = Guid.NewGuid();

        await using var conn = new NpgsqlConnection(fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            insert into users (id, email, password_hash, full_name, role, employment_start) values
            ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'anna@test.dk', 'x', 'Anna Test', 'employee', '2024-01-01')
            on conflict (id) do nothing;

            insert into holiday_requests (id, user_id, account, from_date, to_date, hours, status, decided_at)
            values (@id, 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'weeks_1_5', '2026-12-01', '2026-12-02', 15, @status, @decidedAt);
            """;
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("status", status);
        cmd.Parameters.AddWithValue("decidedAt", (object?)decidedAt ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync();

        return id;
    }
}