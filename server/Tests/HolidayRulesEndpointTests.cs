using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Core;
using Tests;
using Xunit;

public class HolidayRulesEndpointTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task The_rules_from_the_schema_are_returned_and_current()
    {
        using var client = fixture.CreateAuthenticatedClient("employee");

        var rules = await client.GetFromJsonAsync<List<HolidayRuleDto>>("/api/holiday-rules");

        Assert.NotNull(rules);
        // Every known rule has a value, and it applies today
        foreach (var key in HolidayRuleKeys.All)
        {
            var rule = Assert.Single(rules, r => r.Key == key);
            Assert.True(rule.IsCurrent);
            Assert.Null(rule.ValidTo);
        }
        Assert.Equal(2.08m, rules.Single(r => r.Key == HolidayRuleKeys.Weeks1To5DaysPerMonth).Value);
    }

    [Fact]
    public async Task Reading_the_rules_without_a_token_gives_401()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.GetAsync("/api/holiday-rules");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
        [Theory]
    [InlineData("employee")]
    [InlineData("accounting")]
    public async Task Only_the_system_owner_can_apply_a_preset(string role)
    {
        using var client = fixture.CreateAuthenticatedClient(role);

        var response = await client.PostAsJsonAsync(
            "/api/holiday-rules/preset",
            new ApplyHolidayPresetDto(
                "business_esbjerg",
                DanishDate.Today.AddDays(1)));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task An_unknown_preset_is_rejected()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.PostAsJsonAsync(
            "/api/holiday-rules/preset",
            new ApplyHolidayPresetDto(
                "unknown",
                DanishDate.Today.AddDays(1)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_preset_cannot_start_today()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.PostAsJsonAsync(
            "/api/holiday-rules/preset",
            new ApplyHolidayPresetDto(
                "ferieloven_minimum",
                DanishDate.Today));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("ferieloven_minimum", 0, 0)]
    [InlineData("business_esbjerg", 3.083, 5)]
    public void Presets_contain_all_rules(
        string preset, double week6Hours, int debtDays)
    {
        var values = HolidayRulePresets.GetValues(preset);

        Assert.NotNull(values);
        Assert.Equal(HolidayRuleKeys.All.Length, values.Count);

        foreach (var key in HolidayRuleKeys.All)
            Assert.True(values.ContainsKey(key));

        Assert.Equal((decimal)week6Hours,
            values[HolidayRuleKeys.Week6HoursPerMonth]);

        Assert.Equal((decimal)debtDays,
            values[HolidayRuleKeys.MaxDebtDays]);

        Assert.Equal(0m,
            values[HolidayRuleKeys.MaxTransferDays]);
    }
        [Fact]
    public async Task Applying_a_preset_preserves_history_and_rejects_conflicts()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");
        var start = DanishDate.Today.AddDays(1);

        var before = await client.GetFromJsonAsync<List<HolidayRuleDto>>(
            "/api/holiday-rules");

        Assert.NotNull(before);

        try
        {
            var response = await client.PostAsJsonAsync(
                "/api/holiday-rules/preset",
                new ApplyHolidayPresetDto("ferieloven_minimum", start));

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            var after = await client.GetFromJsonAsync<List<HolidayRuleDto>>(
                "/api/holiday-rules");

            Assert.NotNull(after);
            Assert.Equal(before.Count + HolidayRuleKeys.All.Length, after.Count);

            var expected = HolidayRulePresets.GetValues("ferieloven_minimum")!;

            foreach (var old in before)
            {
                var historical = Assert.Single(after, r => r.Id == old.Id);

                Assert.Equal(old.Value, historical.Value);
                Assert.Equal(old.ValidFrom, historical.ValidFrom);
                Assert.True(historical.IsCurrent);
                Assert.Equal(start.AddDays(-1), historical.ValidTo);

                var upcoming = Assert.Single(after,
                    r => r.Key == old.Key && r.ValidFrom == start);

                Assert.Equal(expected[old.Key], upcoming.Value);
                Assert.False(upcoming.IsCurrent);
            }

            var conflict = await client.PostAsJsonAsync(
                "/api/holiday-rules/preset",
                new ApplyHolidayPresetDto("business_esbjerg", start));

            Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);

            var final = await client.GetFromJsonAsync<List<HolidayRuleDto>>(
                "/api/holiday-rules");

            Assert.NotNull(final);
            Assert.Equal(after.Count, final.Count);
        }
        finally
        {
            await using var connection =
                new Npgsql.NpgsqlConnection(fixture.ConnectionString);

            await connection.OpenAsync();

            await using var command = new Npgsql.NpgsqlCommand(
                "DELETE FROM holiday_rules WHERE valid_from = @start",
                connection);

            command.Parameters.AddWithValue("start", start);
            await command.ExecuteNonQueryAsync();
        }
    }
}