using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using AgentRequestTracker.Api.Data;
using AgentRequestTracker.Api.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
var useSqlite = builder.Configuration.GetValue<bool>("UseSqlite");
var skipSeed = builder.Configuration.GetValue<bool>("SkipSeed");

builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (useSqlite)
    {
        options.UseSqlite(connectionString);
    }
    else
    {
        options.UseSqlServer(connectionString);
    }
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthorization();

app.MapControllers();
app.MapFallbackToFile("index.html");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (useSqlite)
    {
        // SQLite is used only for local development/tests; migrations below target SQL Server.
        db.Database.EnsureCreated();
    }
    else
    {
        db.Database.Migrate();
    }

    if (!skipSeed)
    {
        SeedData.EnsureSeeded(db);
    }
}

app.Run();

public partial class Program { }
