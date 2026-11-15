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
        Assert.Contains(result, r => r.Id == pending);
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

    // Inserts the employee (once) and one holiday request with the given status.
    private async Task<Guid> InsertRequestAsync(string status)
    {
        var id = Guid.NewGuid();

        await using var conn = new NpgsqlConnection(fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            insert into users (id, email, password_hash, full_name, role, employment_start) values
            ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'anna@test.dk', 'x', 'Anna Test', 'employee', '2024-01-01')
            on conflict (id) do nothing;

            insert into holiday_requests (id, user_id, account, from_date, to_date, hours, status)
            values (@id, 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'weeks_1_5', '2026-12-01', '2026-12-02', 15, @status);
            """;
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("status", status);
        await cmd.ExecuteNonQueryAsync();

        return id;
    }
}