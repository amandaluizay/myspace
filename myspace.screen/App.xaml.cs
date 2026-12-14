using System.Windows;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Windows.AppNotifications;
using myspace.application.interfaces;
using myspace.application.services;
using myspace.database.extensions;
using myspace.screen.Services;
using myspace.screen.ViewModels;

namespace myspace.screen;

public partial class App : Application
{
    private ServiceProvider? _services;
    private bool _notificationsRegistered;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            var environmentName = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
                ?? "Production";

            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false)
                .AddJsonFile($"appsettings.{environmentName}.json", optional: true)
                .AddEnvironmentVariables()
                .Build();

            var services = new ServiceCollection();
            services.AddSingleton<IConfiguration>(configuration);
            services.AddDatabase(configuration);
            services.AddScoped<INotificationService, NotificationService>();
            services.AddScoped<IRecurringTaskGenerator, RecurringTaskGenerator>();
            services.AddTransient<IPersonalTaskService, PersonalTaskService>();
            services.AddSingleton<IWindowsNotificationService, WindowsNotificationService>();
            services.AddSingleton<NotificationScheduler>();
            services.AddSingleton<RecurringTaskBackgroundService>();
            services.AddSingleton<DeleteTaskBackgroundService>();
            services.AddSingleton<LayoutThemeService>();
            services.AddTransient<MainViewModel>();
            services.AddTransient<MainWindow>();
            _services = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
            _services.MigrateDatabase();

            var notificationManager = AppNotificationManager.Default;
            notificationManager.NotificationInvoked += OnNotificationInvoked;
            notificationManager.Register();
            _notificationsRegistered = true;

            MainWindow = _services.GetRequiredService<MainWindow>();
            MainWindow.Show();
            _services.GetRequiredService<NotificationScheduler>().Start();
            if (configuration.GetValue("RecurringTasks:UseLocalProcessor", true))
            {
                _services.GetRequiredService<RecurringTaskBackgroundService>().Start();
                _services.GetRequiredService<DeleteTaskBackgroundService>().Start();
            }
        }
        catch (Exception exception)
        {
            MessageBox.Show($"MySpace could not start.\n{exception.Message}", "MySpace", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_services is not null)
        {
            _services
                .DisposeAsync()
                .AsTask()
                .GetAwaiter()
                .GetResult();
            _services = null;
        }

        if (_notificationsRegistered)
        {
            var notificationManager = AppNotificationManager.Default;
            notificationManager.NotificationInvoked -= OnNotificationInvoked;
            notificationManager.Unregister();
        }
        base.OnExit(e);
    }

    private void OnNotificationInvoked(
        AppNotificationManager sender,
        AppNotificationActivatedEventArgs args)
    {
        Dispatcher.Invoke(() =>
        {
            if (MainWindow is null)
            {
                return;
            }

            MainWindow.Show();
            MainWindow.Activate();
        });
    }
}
