using System.Net.Http.Json;
using Api.Dtos;

namespace Tests;

public class PublicHolidaysImportTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task Importing_twice_does_not_create_duplicates()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        // First import: the 2 public holidays are new (Banklukkedag is filtered out)
        var first = await client.PostAsync("/api/public-holidays/import?year=2027", null);
        first.EnsureSuccessStatusCode();
        var firstResult = await first.Content.ReadFromJsonAsync<ImportResultDto>();
        Assert.Equal(2, firstResult!.Added);

        // Second import: everything already exists, so nothing is added
        var second = await client.PostAsync("/api/public-holidays/import?year=2027", null);
        second.EnsureSuccessStatusCode();
        var secondResult = await second.Content.ReadFromJsonAsync<ImportResultDto>();
        Assert.Equal(0, secondResult!.Added);

        // The database still holds exactly 2 rows, and no bank day
        var holidays = await client.GetFromJsonAsync<List<PublicHolidayDto>>("/api/public-holidays?year=2027");
        Assert.Equal(2, holidays!.Count);
        Assert.DoesNotContain(holidays, h => h.Name == "Banklukkedag");
    }
}