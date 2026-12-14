using Microsoft.Extensions.Options;
using myspace.application.interfaces;
using myspace.application.services;
using myspace.database.extensions;
using myspace.shared.RabbitMQ.configuration;
using myspace.shared.RabbitMQ.interfaces;
using myspace.shared.RabbitMQ.providers;
using worker.consumers;
using worker.publishers;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IPersonalTaskService, PersonalTaskService>();
builder.Services.AddScoped<IRecurringTaskGenerator, RecurringTaskGenerator>();

var enableRabbitMq = builder.Configuration.GetValue("Worker:EnableRabbitMq", false);
if (enableRabbitMq)
{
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
    builder.Services.AddHostedService<DeleteTaskWorker>();
    builder.Services.AddHostedService<OutboxPublisher>();
}

//builder.Services.AddWindowsService(options =>
//{
//    options.ServiceName = "MySpace Worker";
//});

var host = builder.Build();

await host.RunAsync(CancellationToken.None);
