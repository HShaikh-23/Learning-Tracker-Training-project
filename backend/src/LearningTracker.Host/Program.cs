using LearningTracker.Application.Abstractions;
using LearningTracker.Host;
using LearningTracker.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var configuredConnection = builder.Configuration.GetConnectionString("Tracker")
    ?? throw new InvalidOperationException("The Tracker connection string is required.");
var connection = new SqliteConnectionStringBuilder(configuredConnection) { ForeignKeys = true };
builder.Services.AddDbContext<TrackerDbContext>(options => options.UseSqlite(connection.ToString()));
builder.Services.AddSingleton<IUtcClock, SystemUtcClock>();

var app = builder.Build();

app.Run();

public partial class Program { }
