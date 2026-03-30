using System.IO;
using System.Windows;
using BillingERP.UI.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WpfApplication = System.Windows.Application;

namespace BillingERP.UI;

public partial class App : WpfApplication
{
    private IServiceProvider _serviceProvider = null!;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var environment = Environment.GetEnvironmentVariable("BILLINGERP_ENVIRONMENT") ?? "Development";

        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddJsonFile($"appsettings.{environment}.json", optional: true, reloadOnChange: true)
            .Build();

        var appDataDir = configuration["App:DataDirectory"];
        if (string.IsNullOrWhiteSpace(appDataDir))
        {
            appDataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BillingERP");
        }
        Directory.CreateDirectory(appDataDir);

        var dbFileName = configuration["App:DatabaseFileName"] ?? "billingerp.db";
        var dbPath = Path.Combine(appDataDir, dbFileName);

        var services = new ServiceCollection();

        services.AddSingleton<IConfiguration>(configuration);

        services.AddWpfBlazorWebView();
#if DEBUG
        services.AddBlazorWebViewDeveloperTools();
#endif

        services.AddLogging(builder =>
        {
            builder.AddConfiguration(configuration.GetSection("Logging"));
            builder.AddDebug();
        });

        services.AddBillingERPServices(dbPath);

        services.AddSingleton<ToastService>();
        services.AddSingleton<LoadingService>();
        services.AddSingleton<AuthState>();

        _serviceProvider = services.BuildServiceProvider();

        Resources.Add("services", _serviceProvider);

        await DependencyInjection.InitializeDatabaseAsync(_serviceProvider);

        var mainWindow = new MainWindow();
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_serviceProvider is IDisposable disposable)
            disposable.Dispose();
        base.OnExit(e);
    }
}

