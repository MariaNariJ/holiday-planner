using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Core;
using Tests;
using Xunit;

public class HolidayRuleChangeTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    // Each test uses its own rule, because all tests in this class share one database
    private static object Value(string key, decimal value, string validFrom) => new { key, value, validFrom };

    [Fact]
    public async Task The_system_owner_adds_a_future_value_and_the_old_one_gets_an_end_date()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.PostAsJsonAsync("/api/holiday-rules",
            Value(HolidayRuleKeys.Weeks1To5DaysPerMonth, 2.16m, "2030-01-01"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var rules = (await client.GetFromJsonAsync<List<HolidayRuleDto>>("/api/holiday-rules"))!
            .Where(r => r.Key == HolidayRuleKeys.Weeks1To5DaysPerMonth).ToList();
        Assert.Equal(2, rules.Count);
        Assert.Equal(2.16m, rules[0].Value);                         // newest first
        Assert.Equal(new DateOnly(2029, 12, 31), rules[1].ValidTo);  // old value ends the day before
        Assert.True(rules[1].IsCurrent);                             // and still applies today
    }

    [Fact]
    public async Task A_start_date_that_is_not_in_the_future_gives_400()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.PostAsJsonAsync("/api/holiday-rules",
            Value(HolidayRuleKeys.NoticeMonthsOtherHoliday, 2, "2024-01-01"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_value_on_or_before_the_newest_one_gives_409()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");
        await client.PostAsJsonAsync("/api/holiday-rules", Value(HolidayRuleKeys.MainHolidayDays, 16, "2031-01-01"));

        var same = await client.PostAsJsonAsync("/api/holiday-rules", Value(HolidayRuleKeys.MainHolidayDays, 17, "2031-01-01"));
        var before = await client.PostAsJsonAsync("/api/holiday-rules", Value(HolidayRuleKeys.MainHolidayDays, 17, "2030-06-01"));

        Assert.Equal(HttpStatusCode.Conflict, same.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, before.StatusCode);
    }

    [Fact]
    public async Task An_unknown_rule_gives_400()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.PostAsJsonAsync("/api/holiday-rules", Value("free_pizza_days", 3, "2030-01-01"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_negative_value_gives_400()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.PostAsJsonAsync("/api/holiday-rules",
            Value(HolidayRuleKeys.MaxDebtDays, -1, "2030-01-01"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("accounting")]
    [InlineData("employee")]
    public async Task Only_the_system_owner_can_add_a_value(string role)
    {
        using var client = fixture.CreateAuthenticatedClient(role);

        var response = await client.PostAsJsonAsync("/api/holiday-rules",
            Value(HolidayRuleKeys.Week6HoursPerMonth, 3.2m, "2030-01-01"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
    [Theory]
    [InlineData(0)]
    [InlineData(169)]
    public async Task Invalid_full_time_weekly_hours_give_400(int hours)
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.PostAsJsonAsync("/api/holiday-rules",
            Value(HolidayRuleKeys.FullTimeWeeklyHours, hours, "2030-01-01"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task The_system_owner_can_change_full_time_weekly_hours()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.PostAsJsonAsync("/api/holiday-rules",
            Value(HolidayRuleKeys.FullTimeWeeklyHours, 40m, "2030-01-01"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Theory]
    [InlineData(HolidayRuleKeys.MainHolidayDays)]
    [InlineData(HolidayRuleKeys.NoticeMonthsMainHoliday)]
    [InlineData(HolidayRuleKeys.NoticeMonthsOtherHoliday)]
    public async Task A_fractional_value_for_a_whole_number_rule_gives_400(string key)
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.PostAsJsonAsync("/api/holiday-rules",
            Value(key, 2.5m, "2035-01-01"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_zero_main_holiday_duration_gives_400()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.PostAsJsonAsync("/api/holiday-rules",
            Value(HolidayRuleKeys.MainHolidayDays, 0m, "2035-01-01"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}