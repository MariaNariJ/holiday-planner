using System.Net;
using Npgsql;

namespace Tests;

public class ApprovalDecisionTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private static readonly Guid AccountingUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task Approve_sets_status_and_decision_fields()
    {
        var id = await InsertRequestAsync("pending");

        using var client = fixture.CreateAuthenticatedClient("accounting");
        var response = await client.PostAsync($"/api/approvals/{id}/approve", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var row = await GetRowAsync(id);
        Assert.Equal("approved", row.Status);
        Assert.Equal(AccountingUserId, row.DecidedBy);
        Assert.NotNull(row.DecidedAt);
    }

    [Fact]
    public async Task Deny_sets_status_and_decision_fields()
    {
        var id = await InsertRequestAsync("pending");

        using var client = fixture.CreateAuthenticatedClient("accounting");
        var response = await client.PostAsync($"/api/approvals/{id}/deny", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var row = await GetRowAsync(id);
        Assert.Equal("denied", row.Status);
        Assert.Equal(AccountingUserId, row.DecidedBy);
        Assert.NotNull(row.DecidedAt);
    }

    [Theory]
    [InlineData("approved")]
    [InlineData("denied")]
    [InlineData("cancelled")]
    public async Task Already_handled_request_returns_conflict_and_is_unchanged(string status)
    {
        var id = await InsertRequestAsync(status);

        using var client = fixture.CreateAuthenticatedClient("accounting");
        var response = await client.PostAsync($"/api/approvals/{id}/approve", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var row = await GetRowAsync(id);
        Assert.Equal(status, row.Status);
        Assert.Null(row.DecidedBy);
    }

    [Theory]
    [InlineData("approve")]
    [InlineData("deny")]
    public async Task Unknown_id_returns_not_found(string action)
    {
        using var client = fixture.CreateAuthenticatedClient("accounting");
        var response = await client.PostAsync($"/api/approvals/{Guid.NewGuid()}/{action}", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // Inserts the two users (once) and one holiday request with the given status.
    private async Task<Guid> InsertRequestAsync(string status)
    {
        var id = Guid.NewGuid();

        await using var conn = new NpgsqlConnection(fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            insert into users (id, email, password_hash, full_name, role, employment_start) values
            ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'anna@test.dk', 'x', 'Anna Test', 'employee', '2024-01-01'),
            ('22222222-2222-2222-2222-222222222222', 'accounting@test.dk', 'x', 'Anders Test', 'accounting', '2024-01-01')
            on conflict (id) do nothing;

            insert into holiday_requests (id, user_id, account, from_date, to_date, hours, status)
            values (@id, 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'weeks_1_5', '2026-12-01', '2026-12-02', 15, @status);
            """;
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("status", status);
        await cmd.ExecuteNonQueryAsync();

        return id;
    }

    private async Task<(string Status, Guid? DecidedBy, DateTime? DecidedAt)> GetRowAsync(Guid id)
    {
        await using var conn = new NpgsqlConnection(fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "select status, decided_by, decided_at from holiday_requests where id = @id";
        cmd.Parameters.AddWithValue("id", id);

        await using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();

        return (
            reader.GetString(0),
            reader.IsDBNull(1) ? null : reader.GetGuid(1),
            reader.IsDBNull(2) ? null : reader.GetDateTime(2));
    }
}