using Microsoft.Extensions.Options;
using myspace.shared.RabbitMQ.configuration;
using myspace.shared.RabbitMQ.interfaces;
using myspace.shared.RabbitMQ.providers;
using worker.consumers;

var builder = Host.CreateApplicationBuilder(args);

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

//builder.Services.AddWindowsService(options =>
//{
//    options.ServiceName = "MySpace Worker";
//});

var host = builder.Build();
await host.RunAsync(CancellationToken.None);
