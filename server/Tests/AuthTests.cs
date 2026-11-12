
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Api.Services;
using Infrastructure.Entities;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Tests;

public class AuthTests : IClassFixture<ApiFixture>
{
    private readonly ApiFixture _fixture;
    private readonly HttpClient _client;

    public AuthTests(ApiFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();

        SeedUserAsync().GetAwaiter().GetResult();
    }

    private async Task SeedUserAsync()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = $"test-{Guid.NewGuid():N}@example.com",
            FullName = "Test Employee",
            Role = "employee",
            EmploymentStart = new DateOnly(2026, 1, 1)
        };

        var hasher = new PasswordService();
        user.PasswordHash = hasher.HashPassword(user, "TestPassword123!");

        await using var connection = new NpgsqlConnection(
            _fixture.ConnectionString);

        await connection.OpenAsync();

        await using var command = new NpgsqlCommand("""
            INSERT INTO users
                (id, email, password_hash, full_name, role, employment_start)
            VALUES
                (@id, @email, @password, @name, @role, @start)
            """, connection);

        command.Parameters.AddWithValue("id", user.Id);
        command.Parameters.AddWithValue("email", user.Email);
        command.Parameters.AddWithValue("password", user.PasswordHash);
        command.Parameters.AddWithValue("name", user.FullName);
        command.Parameters.AddWithValue("role", user.Role);
        command.Parameters.AddWithValue("start", user.EmploymentStart.ToDateTime(TimeOnly.MinValue));

        await command.ExecuteNonQueryAsync();

        _testEmail = user.Email;
    }

    private string _testEmail = "";

    [Fact]
    public async Task Login_WithCorrectPassword_ReturnsToken()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            email = _testEmail,
            password = "TestPassword123!"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<LoginResult>();
        Assert.False(string.IsNullOrEmpty(result?.Token));
    }

    [Fact]
    public async Task Login_WithWrongPassword_ReturnsUnauthorized()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            email = _testEmail,
            password = "WrongPassword"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
    
    [Fact]
    public async Task Me_WithValidToken_ReturnsOk()
    {
        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            email = _testEmail,
            password = "TestPassword123!"
        });

        var login = await loginResponse.Content
            .ReadFromJsonAsync<LoginResult>();

        using var request = new HttpRequestMessage(
            HttpMethod.Get, "/api/auth/me");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", login!.Token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }


    private record LoginResult(string Token);
}
