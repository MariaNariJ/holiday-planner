using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Npgsql;

namespace Tests;

public class ApprovalsTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task Pending_returns_only_pending_requests_oldest_first()
    {
        await using (var conn = new NpgsqlConnection(fixture.ConnectionString))
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                insert into users (id, email, password_hash, full_name, role, employment_start)
                values ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'anna@test.dk', 'x', 'Anna Test', 'employee', '2024-01-01');

                insert into holiday_requests (id, user_id, account, from_date, to_date, hours, status, comment, created_at) values
                (gen_random_uuid(), 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'weeks_1_5', '2026-12-01', '2026-12-02', 15, 'pending',   'Newer',     '2026-11-05'),
                (gen_random_uuid(), 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'weeks_1_5', '2026-12-03', '2026-12-04', 15, 'pending',   'Older',     '2026-11-01'),
                (gen_random_uuid(), 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'weeks_1_5', '2026-12-05', '2026-12-06', 15, 'approved',  'Approved',  '2026-11-02'),
                (gen_random_uuid(), 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'weeks_1_5', '2026-12-07', '2026-12-08', 15, 'denied',    'Denied',    '2026-11-03'),
                (gen_random_uuid(), 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'weeks_1_5', '2026-12-09', '2026-12-10', 15, 'cancelled', 'Cancelled', '2026-11-04');
                """;
            await cmd.ExecuteNonQueryAsync();
        }

        var client = fixture.CreateAuthenticatedClient();
        var response = await client.GetAsync("/api/approvals?status=pending");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<List<ApprovalDto>>();

        Assert.NotNull(result);
        Assert.Equal(2, result.Count);
        Assert.All(result, r => Assert.Equal("pending", r.Status));
        Assert.All(result, r => Assert.Equal("Anna Test", r.EmployeeName));
        Assert.Equal(new[] { "Older", "Newer" }, result.Select(r => r.Comment).ToArray());
    }

    [Fact]
    public async Task Unsupported_status_is_rejected()
    {
        var client = fixture.CreateAuthenticatedClient();
        var response = await client.GetAsync("/api/approvals?status=banana");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}