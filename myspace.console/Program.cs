using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using myspace.application.interfaces;
using myspace.application.menus;
using myspace.application.services;
using myspace.database;
using myspace.database.extensions;

var builder = Host.CreateApplicationBuilder(args);

var enableLogging = builder.Configuration.GetValue<bool>("Debug:EnableLogging");

builder.Logging.ClearProviders();

if (enableLogging)
{
    builder.Logging.AddConsole();
}

builder.Services.AddDatabase();
builder.Services.AddTransient<MainMenu>();
builder.Services.AddTransient<IPersonalTaskService, PersonalTaskService>();

var host = builder.Build();

using var scope = host.Services.CreateScope();

var db = scope.ServiceProvider.GetRequiredService<MySpaceDbContext>();
var menu = scope.ServiceProvider.GetRequiredService<MainMenu>();

CancellationToken cancellationToken = default;
await db.Database.MigrateAsync(cancellationToken);

await menu.DisplayWelcomeMenuAsync(cancellationToken);


await host.RunAsync(cancellationToken);
