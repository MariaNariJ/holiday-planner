using System.Net;
using System.Net.Http.Json;

namespace Tests;

public class AuthorizationTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task Unauthenticated_user_cannot_access_approvals()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.GetAsync("/api/approvals");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Employee_cannot_access_approvals()
    {
        using var client = fixture.CreateAuthenticatedClient("employee");

        var response = await client.GetAsync("/api/approvals");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Accounting_can_access_approvals()
    {
        using var client = fixture.CreateAuthenticatedClient("accounting");

        var response = await client.GetAsync("/api/approvals");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
    
    [Fact]
    public async Task System_owner_cannot_access_approvals()
    {
        using var client = fixture.CreateAuthenticatedClient("system_owner");

        var response = await client.GetAsync("/api/approvals");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
    
    
    [Theory]
    [InlineData("accounting")]
    [InlineData("system_owner")]
    public async Task Only_employees_can_send_holiday_requests(string role)
    {
        using var client = fixture.CreateAuthenticatedClient(role);

        var response = await client.PostAsJsonAsync("/api/holiday-requests", new { });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}