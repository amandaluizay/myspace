using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using myspace.application.interfaces;
using myspace.application.services;
using myspace.database;
using myspace.database.extensions;
using myspace.shared.RabbitMQ.configuration;
using myspace.shared.RabbitMQ.interfaces;
using myspace.shared.RabbitMQ.providers;
using worker.consumers;
using worker.publishers;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDatabase();
builder.Services.AddScoped<IPersonalTaskService, PersonalTaskService>();

builder.Services
    .AddOptions<RabbitMqConfig>()
    .Bind(builder.Configuration.GetSection("RabbitMq"))
    .ValidateOnStart();

builder.Services.AddSingleton<
    IValidateOptions<RabbitMqConfig>,
    RabbitMqConfigValidator>();

builder.Services.AddSingleton<
    IRabbitMqConnectionProvider,
    RabbitMqConnectionProvider>();

builder.Services.AddHostedService<Worker>();
builder.Services.AddHostedService<OutboxPublisher>();

//builder.Services.AddWindowsService(options =>
//{
//    options.ServiceName = "MySpace Worker";
//});

var host = builder.Build();

await using (var scope = host.Services.CreateAsyncScope())
{
    var database = scope.ServiceProvider.GetRequiredService<MySpaceDbContext>();
    await database.Database.MigrateAsync(CancellationToken.None);
}

await host.RunAsync(CancellationToken.None);
