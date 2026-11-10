var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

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