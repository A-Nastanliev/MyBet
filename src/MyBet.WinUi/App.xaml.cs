using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.UI.Xaml;
using MyBet.Application;
using MyBet.Infrastructure;
using MyBet.Infrastructure.Ollama;
using MyBet.Persistence;
using MyBet.WinUi.Services;
using MyBet.WinUi.Settings;
using MyBet.WinUi.ViewModels;
using System;
using System.IO;
using System.Threading.Tasks;

namespace MyBet.WinUi;

public partial class App : Microsoft.UI.Xaml.Application
{
    private Window? _window;

    public static IHost Host { get; private set; } = null!;
    public static string DataDirectory { get; private set; } = "";

    public App()
    {
        InitializeComponent();

        DataDirectory = ResolveDataDirectory();

        var builder = Microsoft.Extensions.Hosting.Host.CreateApplicationBuilder(
            new HostApplicationBuilderSettings
            {
                ContentRootPath = AppContext.BaseDirectory
            });

        builder.Configuration.AddJsonFile(source =>
        {
            source.Path = GuiSettingsFile.PathFor(DataDirectory);
            source.Optional = true;
            source.ReloadOnChange = true;
            source.OnLoadException = context => context.Ignore = true;
            source.ResolveFileProvider();
        });
        builder.Configuration.AddEnvironmentVariables();

        builder.Services.AddApplication();
        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.AddUserSettings(DataDirectory);
        builder.Services.AddPersistence(Path.Combine(DataDirectory, "mybet.db"));

        builder.Services.AddHttpClient<OllamaModelCatalog>((sp, client) =>
            client.BaseAddress = new Uri(sp.GetRequiredService<IOptions<OllamaOptions>>().Value.BaseUrl));

        builder.Services.AddSingleton<DialogService>();
        builder.Services.AddSingleton<FolderPickerService>();
        builder.Services.AddSingleton<ImagePickerService>();

        builder.Services.AddTransient<ModelViewModel>();
        builder.Services.AddTransient<HomeFolderViewModel>();
        builder.Services.AddTransient<GalleryViewModel>();
        builder.Services.AddTransient<StatsViewModel>();
        builder.Services.AddTransient<UpdateViewModel>();
        builder.Services.AddTransient<ReviewViewModel>();

        Host = builder.Build();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _window = new MainWindow();
        _window.Closed += (_, _) => ShutDownHost();
        _window.Activate();
    }

    private static void ShutDownHost() => Task.Run(Host.Dispose).GetAwaiter().GetResult();

    private static string ResolveDataDirectory()
    {
        var directory = Environment.GetEnvironmentVariable("MYBET_HOME");

        if (string.IsNullOrWhiteSpace(directory))
            directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MyBet");

        Directory.CreateDirectory(directory);
        return directory;
    }
}