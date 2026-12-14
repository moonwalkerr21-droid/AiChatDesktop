using AiChatDesktop.Infrastructure;
using AiChatDesktop.Views;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json.Serialization;
using System.Windows;

namespace AiChatDesktop;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    private IServiceProvider? _serviceProvider;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();
        services.AddApplicationServices();
        _serviceProvider = services.BuildServiceProvider();

        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        mainWindow.Show();

        // Запускаем проверку в фоне, не блокируя запуск приложения
        _ = CheckForUpdatesAsync();
    }

    private async Task CheckForUpdatesAsync()
    {
        try
        {
            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.UserAgent.TryParseAdd("AiChatDesktop");
            httpClient.Timeout = TimeSpan.FromSeconds(10);

            const string owner = "moonwalkerr21-droid";
            const string repo = "AiChatDesktop";
            var apiUrl = $"https://api.github.com/repos/{owner}/{repo}/releases/latest";

            var release = await httpClient.GetFromJsonAsync<GitHubRelease>(apiUrl);
            if (release?.TagName is null)
                return;

            var remoteVersionStr = release.TagName.TrimStart('v', 'V');
            if (!Version.TryParse(remoteVersionStr, out var remoteVersion))
                return;

            var localVersion = Assembly.GetExecutingAssembly().GetName().Version;
            if (localVersion is null)
                return;

            if (remoteVersion > localVersion)
            {
                Current.Dispatcher.Invoke(() =>
                {
                    MessageBox.Show(
                        $"Доступна новая версия: {remoteVersion.ToString(3)}\nТекущая версия: {localVersion.ToString(3)}",
                        "Обновление",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                });
            }
        }
        catch {}
    }
}

public class GitHubRelease
{
    [JsonPropertyName("tag_name")]
    public string? TagName { get; set; }
}
