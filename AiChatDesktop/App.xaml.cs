using AiChatDesktop.Core.Interfaces;
using AiChatDesktop.Core.Interfaces.Updates;
using AiChatDesktop.Core.Models;
using AiChatDesktop.Infrastructure;
using AiChatDesktop.ViewModels;
using AiChatDesktop.ViewModels.Dialogs;
using AiChatDesktop.Views;
using AiChatDesktop.Views.Dialogs;
using Microsoft.Extensions.DependencyInjection;
using System.IO;
using System.Windows;

namespace AiChatDesktop;

/// <summary>
/// Точка входа приложения и управление жизненным циклом.
/// </summary>
public partial class App : System.Windows.Application
{
    #region Data
    private IServiceProvider? _serviceProvider;
    #endregion

    #region Public
    /// <inheritdoc />
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            var services = new ServiceCollection();

            services.AddApplicationServices();

            _serviceProvider = services.BuildServiceProvider();

            _serviceProvider
                .GetRequiredService<ISettingsMigrationService>()
                .ApplyPendingSettingsMerge();

            _serviceProvider
                .GetRequiredService<ISettingsService>()
                .Load();

            await Task.Run(() => _serviceProvider.GetRequiredService<IChatStorageService>());
            await _serviceProvider.GetRequiredService<SidebarViewModel>().InitializeAsync();

            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();

            mainWindow.Show();

            _ = CheckForUpdatesAsync();
        }
        catch (Exception ex)
        {
            LogUpdate($"Startup error: {ex}");

            MessageBox.Show(
                $"Не удалось запустить AiChatDesktop:\n{ex.Message}",
                "Ошибка запуска",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Shutdown(-1);
        }
    }

    /// <inheritdoc />
    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            (_serviceProvider as IDisposable)?.Dispose();
        }
        catch (Exception ex)
        {
            LogUpdate($"Service provider dispose error: {ex}");
        }

        base.OnExit(e);
    }
    #endregion

    #region Private
    /// <summary>
    /// Проверяет наличие обновления и при необходимости показывает окно установки.
    /// </summary>
    private async Task CheckForUpdatesAsync()
    {
        try
        {
            if (_serviceProvider is null)
            {
                return;
            }

            var updateService = _serviceProvider.GetRequiredService<IUpdateService>();

            var update = await updateService.CheckForUpdatesAsync(
                CancellationToken.None);

            if (update is null)
            {
                return;
            }

            var mainWindow = MainWindow;

            if (mainWindow is null)
            {
                return;
            }

            var availableViewModel = new UpdateAvailableViewModel(update);

            var availableWindow = new UpdateAvailableWindow(availableViewModel)
            {
                Owner = mainWindow
            };

            if (availableWindow.ShowDialog() != true)
            {
                return;
            }

            var progressViewModel = new UpdateProgressViewModel();

            var progressWindow = new UpdateProgressWindow(progressViewModel)
            {
                Owner = mainWindow
            };

            progressWindow.Show();

            var progress = new Progress<UpdateProgressInfo>(
                progressViewModel.Report);

            try
            {
                await updateService.InstallUpdateAsync(
                    update,
                    availableViewModel.KeepSettings,
                    progress,
                    CancellationToken.None);
            }
            catch (Exception ex)
            {
                LogUpdate($"Update install error: {ex}");

                progressViewModel.Fail(ex.Message);
            }
        }
        catch (Exception ex)
        {
            LogUpdate($"Update check failed: {ex}");
        }
    }

    /// <summary>
    /// Записывает диагностическое сообщение механизма обновления.
    /// </summary>
    private static void LogUpdate(string message)
    {
        try
        {
            var path = Path.Combine(
                Path.GetTempPath(),
                "AiChatDesktop_update.log");

            File.AppendAllText(
                path,
                $"[{DateTime.Now:O}] {message}{Environment.NewLine}");
        }
        catch
        {
        }
    }
    #endregion
}
