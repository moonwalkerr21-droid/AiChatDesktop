using AiChatDesktop.Core.Common;
using AiChatDesktop.Core.Interfaces.Updates;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json.Nodes;
using System.Windows;

namespace AiChatDesktop.Updates.Infrastructure;

/// <summary>
/// Запускает отдельный процесс установки подготовленного обновления.
/// </summary>
public sealed class UpdateInstaller : IUpdateInstaller
{
    #region Data
    private readonly ILogger<UpdateInstaller> _logger;
    #endregion

    #region .ctor
    /// <summary>
    /// Инициализирует установщик обновлений.
    /// </summary>
    /// <param name="logger">Логгер.</param>
    public UpdateInstaller(ILogger<UpdateInstaller> logger)
    {
        _logger = logger;
    }
    #endregion

    #region Public
    /// <inheritdoc />
    public void LaunchUpdater(
        string stagingDirectory,
        string appDirectory,
        bool keepSettings)
    {
        var exePath = Environment.ProcessPath
            ?? Path.Combine(appDirectory, "AiChatDesktop.exe");

        var exeName = Path.GetFileName(exePath);

        var workDirectory = Path.GetDirectoryName(stagingDirectory)
            ?? throw new InvalidOperationException(
                "Не удалось определить рабочий каталог обновления.");

        var scriptPath = Path.Combine(
            workDirectory,
            "apply_update.ps1");

        var markerPath = Path.Combine(
            appDirectory,
            UpdateConstants.PendingMarkerFileName);

        if (!File.Exists(Path.Combine(
            stagingDirectory,
            "AiChatDesktop.exe")))
        {
            throw new InvalidOperationException(
                "В staging отсутствует AiChatDesktop.exe — обновление отменено.");
        }

        var marker = new JsonObject
        {
            ["keepSettings"] = keepSettings
        };

        AtomicFile.WriteAllText(
            markerPath,
            marker.ToJsonString());

        try
        {
            var script = BuildUpdaterScript(
                Environment.ProcessId,
                stagingDirectory,
                appDirectory,
                exeName);

            File.WriteAllText(
                scriptPath,
                script,
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

            var startInfo = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                WorkingDirectory = workDirectory
            };

            startInfo.ArgumentList.Add("-NoProfile");
            startInfo.ArgumentList.Add("-ExecutionPolicy");
            startInfo.ArgumentList.Add("Bypass");
            startInfo.ArgumentList.Add("-WindowStyle");
            startInfo.ArgumentList.Add("Hidden");
            startInfo.ArgumentList.Add("-File");
            startInfo.ArgumentList.Add(scriptPath);

            using var process = Process.Start(startInfo)
                ?? throw new InvalidOperationException(
                    "Не удалось запустить процесс установки обновления.");

            _logger.LogInformation(
                "Отдельный процесс установки обновления запущен. PID={ProcessId}.",
                process.Id);

            System.Windows.Application.Current.Dispatcher.Invoke(
                () => System.Windows.Application.Current.Shutdown());
        }
        catch
        {
            try
            {
                File.Delete(markerPath);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Не удалось удалить маркер ожидающего обновления.");
            }

            throw;
        }
    }
    #endregion

    #region Private
    /// <summary>
    /// Создаёт PowerShell-скрипт, устанавливающий обновление после закрытия приложения.
    /// </summary>
    private static string BuildUpdaterScript(
        int currentPid,
        string stagingDirectory,
        string appDirectory,
        string exeName)
    {
        return $$"""
			$ErrorActionPreference = 'Continue'
			$pidToWait = {{currentPid}}
			$staging   = '{{stagingDirectory.Replace("'", "''")}}'
			$appDir    = '{{appDirectory.Replace("'", "''")}}'
			$exeName   = '{{exeName.Replace("'", "''")}}'

			$log      = Join-Path $env:TEMP 'AiChatDesktop_update_ps.log'
			$roboLog  = Join-Path $env:TEMP 'AiChatDesktop_robocopy.log'

			"=== $(Get-Date -Format o) PS updater start ===" | Out-File $log -Append -Encoding UTF8
			"pidToWait=$pidToWait staging=$staging appDir=$appDir exeName=$exeName" | Out-File $log -Append -Encoding UTF8

			try {
				Wait-Process -Id $pidToWait -Timeout 60 -ErrorAction SilentlyContinue
			}
			catch {
			}

			if (Get-Process -Id $pidToWait -ErrorAction SilentlyContinue) {
				"ERROR: application process is still running; refusing to copy files." | Out-File $log -Append -Encoding UTF8
				exit 98
			}

			# Пользовательский settings.json не заменяется файлами релиза.
			$template = Join-Path $staging 'settings.template.json'

			if (Test-Path -LiteralPath $template -PathType Leaf) {
				try {
					Copy-Item -LiteralPath $template -Destination (Join-Path $appDir 'settings.template.json') -Force -ErrorAction Stop
				}
				catch {
					"ERROR: failed to copy settings template: $_" | Out-File $log -Append -Encoding UTF8
					exit 96
				}
			}

			# Пользовательские настройки, база данных, DPAPI-ключ и резервные файлы
			# исключены из копирования.
			robocopy $staging $appDir /E /IS /IT /XF settings.json settings.template.json pending_update.json "*.db" "*.db-*" "*.key" "*.bak" /XD "localdb*" /R:5 /W:1 /NFL /NDL /NJH /NJS /NP "/LOG+:$roboLog"
			$rc = $LASTEXITCODE

			"robocopy exit code=$rc" | Out-File $log -Append -Encoding UTF8

			if ($rc -ge 8) {
				"ERROR: robocopy failed, exit code $rc. Application will not be restarted." | Out-File $log -Append -Encoding UTF8
				exit $rc
			}

			$startExe = Join-Path $appDir $exeName

			if (-not (Test-Path -LiteralPath $startExe -PathType Leaf)) {
				"ERROR: installed executable is missing." | Out-File $log -Append -Encoding UTF8
				exit 97
			}

			"starting $startExe" | Out-File $log -Append -Encoding UTF8
			Start-Process -FilePath $startExe -WorkingDirectory $appDir

			Start-Sleep -Seconds 1

			Remove-Item -LiteralPath $staging -Recurse -Force -ErrorAction SilentlyContinue
			Remove-Item -LiteralPath $PSScriptRoot -Recurse -Force -ErrorAction SilentlyContinue

			"=== updater finished ===" | Out-File $log -Append -Encoding UTF8
			""";
    }
    #endregion
}