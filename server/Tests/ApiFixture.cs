using System.Net;
using System.Text;
using Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Testcontainers.PostgreSql;
using Api.Services;
using Infrastructure.Entities;
using System.Net.Http.Headers;

namespace Tests;

public class ApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("postgres:17").Build();

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;

    public string ConnectionString => _db.GetConnectionString();
    public HttpClient CreateAuthenticatedClient(string role = "accounting", Guid? userId = null)
    {
        var client = Factory.CreateClient();

        var user = new User
        {
            Id = userId ?? Guid.Parse("22222222-2222-2222-2222-222222222222"),
            Email = "accounting@test.dk",
            Role = role
        };

        using var scope = Factory.Services.CreateScope();
        var jwtService = scope.ServiceProvider.GetRequiredService<JwtService>();
        var token = jwtService.GenerateToken(user);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return client;
    }
    public async Task InitializeAsync()
    {
        await _db.StartAsync();                       // start a temporary PostgreSQL in Docker
        await ApplySchemaAsync();                     // create the tables

        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            // Point the API at the temporary database
            builder.UseSetting("ConnectionStrings:Default", _db.GetConnectionString());

            // Replace the real internet call with fake data
            builder.ConfigureServices(services =>
                services.AddHttpClient<NagerDateClient>()
                        .ConfigurePrimaryHttpMessageHandler(() => new FakeNagerHandler()));
        });
    }

    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
        await _db.DisposeAsync();
    }

    private async Task ApplySchemaAsync()
    {
        var sql = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "schema.sql"));
        await using var connection = new NpgsqlConnection(_db.GetConnectionString());
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}

// Pretends to be Nager.Date, so the test doesn't depend on the internet
public class FakeNagerHandler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        const string json = """
                             [
                               { "date": "2027-01-01", "localName": "Nytårsdag", "name": "New Year's Day", "types": ["Public"] },
                               { "date": "2027-05-07", "localName": "Banklukkedag", "name": "Bank Closing Day", "types": ["Bank", "School", "Optional"] },
                               { "date": "2027-12-25", "localName": "Juledag", "name": "Christmas Day", "types": ["Public"] }
                             ]
                             """;

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });
    }
}