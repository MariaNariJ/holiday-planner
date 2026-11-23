using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Tests;
using Xunit;

public class CompanyDaysOffTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    // Each test uses its own date, because all tests in this class share one database
    private static object Day(string date, string name = "Company day off") => new { date, name };

    private static async Task<List<PublicHolidayDto>> GetYear(HttpClient client, int year) =>
        (await client.GetFromJsonAsync<List<PublicHolidayDto>>($"/api/public-holidays?year={year}"))!;

    [Fact]
    public async Task The_system_owner_adds_a_company_day_off()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.PostAsJsonAsync("/api/public-holidays/company", Day("2030-12-24", "Christmas Eve"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var day = Assert.Single(await GetYear(client, 2030), d => d.Date == new DateOnly(2030, 12, 24));
        Assert.Equal("Christmas Eve", day.Name);
        Assert.Equal("company", day.Kind);
    }

    [Fact]
    public async Task A_date_that_is_already_used_gives_409()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");
        await client.PostAsJsonAsync("/api/public-holidays/company", Day("2030-12-31"));

        var response = await client.PostAsJsonAsync("/api/public-holidays/company", Day("2030-12-31"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task An_empty_name_gives_400()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.PostAsJsonAsync("/api/public-holidays/company", Day("2030-06-01", "   "));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task The_system_owner_removes_a_company_day_off()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");
        var created = await (await client.PostAsJsonAsync("/api/public-holidays/company", Day("2030-05-02")))
            .Content.ReadFromJsonAsync<PublicHolidayDto>();

        var response = await client.DeleteAsync($"/api/public-holidays/{created!.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.DoesNotContain(await GetYear(client, 2030), d => d.Id == created.Id);
    }

    [Fact]
    public async Task A_public_holiday_cannot_be_removed()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");
        await client.PostAsync("/api/public-holidays/import?year=2027", null); // fake data: 1 Jan and 25 Dec 2027
        var newYear = Assert.Single(await GetYear(client, 2027), d => d.Date == new DateOnly(2027, 1, 1));

        var response = await client.DeleteAsync($"/api/public-holidays/{newYear.Id}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("public", newYear.Kind);
    }

    [Fact]
    public async Task Removing_an_unknown_day_gives_404()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.DeleteAsync($"/api/public-holidays/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("accounting")]
    [InlineData("employee")]
    public async Task Only_the_system_owner_can_change_days_off(string role)
    {
        using var client = fixture.CreateAuthenticatedClient(role);

        var add = await client.PostAsJsonAsync("/api/public-holidays/company", Day("2030-03-03"));
        var import = await client.PostAsync("/api/public-holidays/import?year=2027", null);
        var delete = await client.DeleteAsync($"/api/public-holidays/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Forbidden, add.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, import.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
    }

    [Fact]
    public async Task An_employee_can_read_the_days_off()
    {
        using var client = fixture.CreateAuthenticatedClient("employee");

        var response = await client.GetAsync("/api/public-holidays?year=2030");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}