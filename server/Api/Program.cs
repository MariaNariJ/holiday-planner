using Infrastructure;
using LinqToDB;
using LinqToDB.AspNet;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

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

if (app.Environment.IsDevelopment())
{
    app.UseOpenApi();    // /swagger/v1/swagger.json
    app.UseSwaggerUi();  // /swagger
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program { }