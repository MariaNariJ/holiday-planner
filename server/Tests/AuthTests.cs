using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Api.Services;
using Infrastructure.Entities;
using Npgsql;
using System.IdentityModel.Tokens.Jwt;

namespace Tests;

public class AuthTests : IClassFixture<ApiFixture>
{
    private const string Password = "TestPassword123!";
    private const string NewPassword = "MyOwnPassword456!";

    private readonly ApiFixture _fixture;
    private readonly HttpClient _client;
    private readonly string _testEmail;    // a normal user
    private readonly string _newUserEmail; // a user who must choose their own password

    public AuthTests(ApiFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();

        _testEmail = SeedUserAsync(mustChangePassword: false).GetAwaiter().GetResult();
        _newUserEmail = SeedUserAsync(mustChangePassword: true).GetAwaiter().GetResult();
    }

    private async Task<string> SeedUserAsync(bool mustChangePassword)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = $"test-{Guid.NewGuid():N}@example.com",
            FullName = "Test Employee",
            Role = "employee",
            EmploymentStart = new DateOnly(2026, 1, 1)
        };
        user.PasswordHash = new PasswordService().HashPassword(user, Password);

        await using var connection = new NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand("""
            INSERT INTO users
                (id, email, password_hash, full_name, role, employment_start, must_change_password)
            VALUES
                (@id, @email, @password, @name, @role, @start, @mustChange)
            """, connection);

        command.Parameters.AddWithValue("id", user.Id);
        command.Parameters.AddWithValue("email", user.Email);
        command.Parameters.AddWithValue("password", user.PasswordHash);
        command.Parameters.AddWithValue("name", user.FullName);
        command.Parameters.AddWithValue("role", user.Role);
        command.Parameters.AddWithValue("start", user.EmploymentStart.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("mustChange", mustChangePassword);

        await command.ExecuteNonQueryAsync();

        return user.Email;
    }

    private async Task<LoginResult> LoginAsync(string email, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<LoginResult>())!;
    }

    private HttpClient ClientWith(string token)
    {
        var client = _fixture.Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    // ---------- Log in (old tests) ----------

    [Fact]
    public async Task Login_WithCorrectPassword_ReturnsToken()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            email = _testEmail,
            password = Password
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<LoginResult>();
        Assert.False(string.IsNullOrEmpty(result?.Token));
    }

    [Fact]
    public async Task Login_TokenContainsTheFullName()
    {
        var login = await LoginAsync(_testEmail, Password);

        var token = new JwtSecurityTokenHandler().ReadJwtToken(login.Token);

        Assert.Equal("Test Employee", token.Claims.First(c => c.Type == "name").Value);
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
        var login = await LoginAsync(_testEmail, Password);

        var response = await ClientWith(login.Token).GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // ---------- First login: choose your own password ----------

    [Fact]
    public async Task Login_NormalUser_DoesNotHaveToChangePassword()
    {
        var login = await LoginAsync(_testEmail, Password);

        Assert.False(login.User.MustChangePassword);
    }

    [Fact]
    public async Task Login_NewUser_MustChangePassword()
    {
        var login = await LoginAsync(_newUserEmail, Password);

        Assert.True(login.User.MustChangePassword);
    }

    [Fact]
    public async Task NewUser_IsBlockedFromEverythingExceptAuth()
    {
        var client = ClientWith((await LoginAsync(_newUserEmail, Password)).Token);

        var balance = await client.GetAsync("/api/me/balance");
        var me = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Forbidden, balance.StatusCode);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_WithWrongCurrentPassword_ReturnsBadRequest()
    {
        var client = ClientWith((await LoginAsync(_newUserEmail, Password)).Token);

        var response = await client.PostAsJsonAsync("/api/auth/change-password", new
        {
            currentPassword = "NotMyPassword123",
            newPassword = NewPassword
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_TooShort_ReturnsBadRequest()
    {
        var client = ClientWith((await LoginAsync(_newUserEmail, Password)).Token);

        var response = await client.PostAsJsonAsync("/api/auth/change-password", new
        {
            currentPassword = Password,
            newPassword = "short"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_SameAsCurrent_ReturnsBadRequest()
    {
        var client = ClientWith((await LoginAsync(_newUserEmail, Password)).Token);

        var response = await client.PostAsJsonAsync("/api/auth/change-password", new
        {
            currentPassword = Password,
            newPassword = Password
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_Success_UnlocksUserAndReplacesPassword()
    {
        var client = ClientWith((await LoginAsync(_newUserEmail, Password)).Token);

        var response = await client.PostAsJsonAsync("/api/auth/change-password", new
        {
            currentPassword = Password,
            newPassword = NewPassword
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // The new token is no longer locked
        var result = await response.Content.ReadFromJsonAsync<TokenResult>();
        var balance = await ClientWith(result!.Token).GetAsync("/api/me/balance");
        Assert.NotEqual(HttpStatusCode.Forbidden, balance.StatusCode);

        // The new password works and the flag is gone
        var again = await LoginAsync(_newUserEmail, NewPassword);
        Assert.False(again.User.MustChangePassword);

        // The temporary password no longer works
        var old = await _client.PostAsJsonAsync("/api/auth/login", new { email = _newUserEmail, password = Password });
        Assert.Equal(HttpStatusCode.Unauthorized, old.StatusCode);
    }

    private record LoginResult(string Token, LoginUser User);
    private record LoginUser(bool MustChangePassword);
    private record TokenResult(string Token);
}