using System.IO;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MassVideoEditor.Core.Interfaces;
using MassVideoEditor.Services;
using MassVideoEditor.UI.ViewModels;

namespace MassVideoEditor.UI;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    public App()
    {
        ServiceCollection services = new();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();
    }

    private void ConfigureServices(ServiceCollection services)
    {
        // Logging
        services.AddLogging(builder =>
        {
            builder.AddConsole();
            builder.AddFile(Path.Combine("logs", $"{DateTime.Now:yyyy-MM-dd}.log"));
        });

        // Core and Services
        services.AddSingleton<IFFprobeService, FFprobeService>();
        services.AddSingleton<IFFmpegRunner, FFmpegRunner>();
        services.AddSingleton<IPipelineBuilder, PipelineBuilder>();

        // ViewModels and Views
        services.AddTransient<MainWindowViewModel>();
        services.AddTransient<MainWindow>();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var mainWindow = _serviceProvider?.GetRequiredService<MainWindow>();
        mainWindow?.Show();
    }
}
