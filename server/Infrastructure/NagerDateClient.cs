using System.Net.Http.Json;

namespace Infrastructure;

public record NagerHoliday(DateOnly Date, string LocalName, string Name, string[] Types);

public class NagerDateClient(HttpClient http)
{
    public async Task<List<NagerHoliday>> GetDanishHolidays(int year)
    {
        var url = $"https://date.nager.at/api/v3/PublicHolidays/{year}/DK";
        return await http.GetFromJsonAsync<List<NagerHoliday>>(url) ?? [];
    }
}