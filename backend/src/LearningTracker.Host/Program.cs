using LearningTracker.Application;
using LearningTracker.Application.Abstractions;
using LearningTracker.Api;
using LearningTracker.Api.Contracts;
using LearningTracker.Host;
using LearningTracker.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using System.Text.Json.Nodes;

var builder = WebApplication.CreateBuilder(args);
if (string.IsNullOrWhiteSpace(builder.Configuration["urls"]) &&
    string.IsNullOrWhiteSpace(builder.Configuration["ASPNETCORE_URLS"]))
{
    builder.WebHost.UseUrls("http://127.0.0.1:5000");
}

var configuredConnection = builder.Configuration.GetConnectionString("Tracker")
    ?? throw new InvalidOperationException("The Tracker connection string is required.");
var connection = new SqliteConnectionStringBuilder(configuredConnection) { ForeignKeys = true };
builder.Services.AddDbContext<TrackerDbContext>(options => options.UseSqlite(connection.ToString()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemResponses>();
builder.Services.AddValidation();
builder.Services.AddOpenApi(options =>
{
    options.AddSchemaTransformer((schema, context, _) =>
    {
        if (context.JsonPropertyInfo?.Name == "status")
        {
            schema.Type = JsonSchemaType.String;
            schema.Enum =
            [
                JsonValue.Create("NotStarted"),
                JsonValue.Create("InProgress"),
                JsonValue.Create("Completed")
            ];
        }

        if (context.JsonPropertyInfo?.Name == "email")
        {
            schema.Format = "email";
        }

        if (context.JsonTypeInfo.Type == typeof(LearnerInput) ||
            context.JsonTypeInfo.Type == typeof(CourseInput) ||
            context.JsonTypeInfo.Type == typeof(LearnerResponse) ||
            context.JsonTypeInfo.Type == typeof(CourseResponse))
        {
            schema.AdditionalPropertiesAllowed = false;
        }

        return Task.CompletedTask;
    });
});
builder.Services.AddSingleton<IUtcClock, SystemUtcClock>();
builder.Services.AddSingleton<ITrackerRules, TrackerRulesAdapter>();
builder.Services.AddScoped<LearnerRepository>();
builder.Services.AddScoped<CourseRepository>();
builder.Services.AddScoped<ILearnerStore, LearnerStoreAdapter>();
builder.Services.AddScoped<ICourseStore, CourseStoreAdapter>();
builder.Services.AddScoped<LearnerService>();
builder.Services.AddScoped<CourseService>();
builder.Services.AddScoped<SummaryService>();
builder.Services.AddScoped<ILearnerApi, LearnerApiAdapter>();
builder.Services.AddScoped<ICourseApi, CourseApiAdapter>();
builder.Services.AddScoped<ISummaryApi, SummaryApiAdapter>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.Use(async (context, next) =>
{
    await next();
    if (context.Response.StatusCode >= StatusCodes.Status400BadRequest)
    {
        var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("HttpRequestFailures");
        logger.LogWarning(
            "HTTP request completed with {StatusCode} for {RequestMethod} {RequestPath}",
            context.Response.StatusCode,
            context.Request.Method,
            context.Request.Path);
    }
});

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TrackerDbContext>();
    var clock = scope.ServiceProvider.GetRequiredService<IUtcClock>();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseInitialization");
    try
    {
        await db.Database.OpenConnectionAsync();
        await db.Database.MigrateAsync();
        await SeedData.InitializeAsync(db, DateOnly.FromDateTime(clock.UtcNow.UtcDateTime), logger);
    }
    catch (Exception exception)
    {
        logger.LogError(exception, "Application database startup failed");
        throw;
    }
}

if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
{
    app.MapOpenApi();
}

app.MapLearnerEndpoints();
app.MapCourseEndpoints();
app.MapSummaryEndpoints();

app.Run();

public partial class Program { }
