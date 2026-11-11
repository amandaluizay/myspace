using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using myspace.application.interfaces;
using myspace.application.services;
using myspace.database;
using myspace.database.extensions;
using myspace.screen.ViewModels;

namespace myspace.screen;

public partial class App : Application
{
    private ServiceProvider? _services;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            var services = new ServiceCollection();
            services.AddDatabase();
            services.AddTransient<IPersonalTaskService, PersonalTaskService>();
            services.AddTransient<MainViewModel>();
            services.AddTransient<MainWindow>();
            _services = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

            using (var scope = _services.CreateScope())
            {
                var database = scope.ServiceProvider.GetRequiredService<MySpaceDbContext>();
                database.Database.Migrate();
            }

            MainWindow = _services.GetRequiredService<MainWindow>();
            MainWindow.Show();
        }
        catch (Exception exception)
        {
            MessageBox.Show($"MySpace could not start.\n{exception.Message}", "MySpace", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }
}
