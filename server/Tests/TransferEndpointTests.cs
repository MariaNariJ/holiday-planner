using System.Net.Http.Json;
using Npgsql;

namespace Tests;

// #173: only approved transfers move holiday. Pending and denied ones change nothing.
public class TransferEndpointTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    [Theory]
    [InlineData("approved", 37)]
    [InlineData("pending", 0)]
    [InlineData("denied", 0)]
    public async Task Only_an_approved_transfer_shows_in_the_ledger(string status, int expectedHours)
    {
        var userId = await InsertEmployeeWithTransferAsync(status);
        using var client = fixture.CreateAuthenticatedClient("accounting");

        var ledger = await client.GetFromJsonAsync<LedgerResult>($"/api/users/{userId}/ledger?to=2028-01-31");

        var december = ledger!.Weeks1To5.Single(m => m.Month == new DateOnly(2027, 12, 1));
        Assert.Equal(expectedHours, december.Transferred);
    }

    // A full-time employee from Sep 2026 who asked to move 37 h (5 days) that would expire on 31 Dec 2027
    private async Task<Guid> InsertEmployeeWithTransferAsync(string status)
    {
        var userId = Guid.NewGuid();

        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("""
            insert into users (id, email, password_hash, full_name, role, employment_start)
            values (@id, @email, 'not-a-real-hash', 'Transfer Test', 'employee', '2026-09-01');

            insert into work_schedules (user_id, valid_from,
                mon_from, mon_to, tue_from, tue_to, wed_from, wed_to, thu_from, thu_to, fri_from, fri_to)
            values (@id, '2026-09-01',
                '08:00', '15:30', '08:00', '15:30', '08:00', '15:30', '08:00', '15:30', '08:00', '15:00');

            insert into transfer_requests (requested_by, account, hours, expires_on, status)
            values (@id, 'weeks_1_5', 37, '2027-12-31', @status);
            """, connection);

        command.Parameters.AddWithValue("id", userId);
        command.Parameters.AddWithValue("email", $"{userId}@test.dk");
        command.Parameters.AddWithValue("status", status);
        await command.ExecuteNonQueryAsync();

        return userId;
    }

    private record LedgerResult(List<LedgerRow> Weeks1To5);
    private record LedgerRow(DateOnly Month, decimal Transferred);
}