using System.Net;
using System.Net.Http.Json;
using Npgsql;

namespace Tests;

// #173: only approved transfers move holiday, and never more than the holiday that expires on that date.
public class TransferEndpointTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    // The user CreateAuthenticatedClient logs in as. Approving saves this id as decided_by.
    private static readonly Guid AccountingId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    // The test database has max_transfer_days = 0 (transfers turned off), so this also shows
    // that an already approved transfer still counts after the rule is turned off.
    [Theory]
    [InlineData("approved", 37)]
    [InlineData("pending", 0)]
    [InlineData("denied", 0)]
    public async Task Only_an_approved_transfer_shows_in_the_ledger(string status, int expectedHours)
    {
        var (userId, _) = await InsertEmployeeWithTransferAsync(status, 37m);
        using var client = fixture.CreateAuthenticatedClient("accounting");

        var ledger = await client.GetFromJsonAsync<LedgerResult>($"/api/users/{userId}/ledger?to=2028-01-31");

        var december = ledger!.Weeks1To5.Single(m => m.Month == new DateOnly(2027, 12, 1));
        Assert.Equal(expectedHours, december.Transferred);
    }

    [Fact]
    public async Task A_transfer_that_fits_in_the_expiring_holiday_can_be_approved()
    {
        var (_, transferId) = await InsertEmployeeWithTransferAsync("pending", 37m);
        using var client = fixture.CreateAuthenticatedClient("accounting");

        var response = await client.PostAsync($"/api/transfer-requests/{transferId}/approve", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task A_transfer_bigger_than_the_expiring_holiday_is_refused()
    {
        // Only 24.96 days (184.70 h) expire on 31 Dec 2027
        var (_, transferId) = await InsertEmployeeWithTransferAsync("pending", 200m);
        using var client = fixture.CreateAuthenticatedClient("accounting");

        var response = await client.PostAsync($"/api/transfer-requests/{transferId}/approve", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // A full-time employee from Sep 2026 who asked to move holiday that would expire on 31 Dec 2027
    private async Task<(Guid UserId, Guid TransferId)> InsertEmployeeWithTransferAsync(string status, decimal hours)
    {
        var userId = Guid.NewGuid();
        var transferId = Guid.NewGuid();

        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("""
            insert into users (id, email, password_hash, full_name, role, employment_start)
            values (@accountingId, 'accounting-transfer@test.dk', 'not-a-real-hash', 'Test Accounting', 'accounting', '2020-01-01')
            on conflict do nothing;

            insert into users (id, email, password_hash, full_name, role, employment_start)
            values (@id, @email, 'not-a-real-hash', 'Transfer Test', 'employee', '2026-09-01');

            insert into work_schedules (user_id, valid_from,
                mon_from, mon_to, tue_from, tue_to, wed_from, wed_to, thu_from, thu_to, fri_from, fri_to)
            values (@id, '2026-09-01',
                '08:00', '15:30', '08:00', '15:30', '08:00', '15:30', '08:00', '15:30', '08:00', '15:00');

            insert into transfer_requests (id, requested_by, account, hours, expires_on, status)
            values (@transferId, @id, 'weeks_1_5', @hours, '2027-12-31', @status);
            """, connection);

        command.Parameters.AddWithValue("accountingId", AccountingId);
        command.Parameters.AddWithValue("id", userId);
        command.Parameters.AddWithValue("email", $"{userId}@test.dk");
        command.Parameters.AddWithValue("transferId", transferId);
        command.Parameters.AddWithValue("hours", hours);
        command.Parameters.AddWithValue("status", status);
        await command.ExecuteNonQueryAsync();

        return (userId, transferId);
    }

    private record LedgerResult(List<LedgerRow> Weeks1To5);
    private record LedgerRow(DateOnly Month, decimal Transferred);
}