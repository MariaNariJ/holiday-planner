using Infrastructure;
using LinqToDB;
using LinqToDB.AspNet;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddScoped<PasswordService>();

builder.Services.AddScoped<BalanceService>();

builder.Services.AddScoped<JwtService>();

// JWT Authentication
var jwtKey = builder.Configuration["Jwt:Key"]
             ?? throw new InvalidOperationException("JWT key is missing.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey)),

            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,

            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins("https://holiday-planner-client.onrender.com")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// Database: Linq2db with PostgreSQL
var connectionString = builder.Configuration.GetConnectionString("Default")
                       ?? throw new InvalidOperationException("Connection string 'Default' is missing.");

builder.Services.AddLinqToDBContext<AppDataConnection>((_, options) =>
    options.UsePostgreSQL(connectionString));

builder.Services.AddHttpClient<NagerDateClient>();

// NSwag: generates the OpenAPI document from our controllers
builder.Services.AddOpenApiDocument(config =>
{
    config.Title = "Holiday Planner API";
    config.Version = "v1";
});

var app = builder.Build();

app.UseOpenApi();
app.UseSwaggerUi();

// Only redirect to https outside development. Locally the Vite proxy talks to the API over http.
if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();

app.UseCors("Frontend");
app.UseAuthentication();

// A user with a temporary password may only use /api/auth (log in, me, change password)
app.Use(async (context, next) =>
{
    var path = context.Request.Path;
    if (context.User.HasClaim("must_change_password", "true")
        && path.StartsWithSegments("/api")
        && !path.StartsWithSegments("/api/auth"))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await context.Response.WriteAsJsonAsync(new { message = "You must change your password first." });
        return;
    }

    await next();
});

app.UseAuthorization();

app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDataConnection>();
    var passwordService = scope.ServiceProvider.GetRequiredService<PasswordService>();

    await AdminSeeder.SeedAsync(db, passwordService, app.Configuration);
}

app.Run();

public partial class Program { }