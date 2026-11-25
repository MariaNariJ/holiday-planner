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
}