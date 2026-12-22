using AiChatDesktop.Infrastructure;
using AiChatDesktop.Services.Interfaces;
using AiChatDesktop.Views;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Net.Http.Json;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Controls;

namespace AiChatDesktop;

/// <summary>Точка входа приложения и проверка/установка обновлений.</summary>
public partial class App : Application
{
	private const string Owner = "moonwalkerr21-droid";
	private const string Repo = "AiChatDesktop";
	private const string PendingMarkerFileName = "pending_update.json";
	private const string SettingsFileName = "settings.json";
	private const string SettingsTemplateFileName = "settings.template.json";

	private const long MaxUpdateArchiveBytes = 512L * 1024 * 1024;
	private const long MaxExtractedUpdateBytes = 1024L * 1024 * 1024;
	private const int MaxUpdateArchiveEntries = 10_000;

	private IServiceProvider? _serviceProvider;

	protected override void OnStartup(StartupEventArgs e)
	{
		base.OnStartup(e);
		ApplyPendingSettingsMerge();

		try
		{
			var services = new ServiceCollection();
			services.AddApplicationServices();
			_serviceProvider = services.BuildServiceProvider();

			// Загружаем настройки до создания главного окна: legacy API-ключ
			// будет сразу мигрирован из plaintext в DPAPI.
			_serviceProvider.GetRequiredService<ISettingsService>().Load();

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

	private async Task CheckForUpdatesAsync()
	{
		try
		{
			using var httpClient = new HttpClient();
			httpClient.DefaultRequestHeaders.UserAgent.TryParseAdd("AiChatDesktop");
			httpClient.Timeout = TimeSpan.FromSeconds(10);

			var apiUrl = $"https://api.github.com/repos/{Owner}/{Repo}/releases/latest";
			var release = await httpClient.GetFromJsonAsync<GitHubRelease>(apiUrl);

			if (release?.TagName is null)
			{
				return;
			}

			var remoteVersionText = release.TagName.TrimStart('v', 'V');
			if (!Version.TryParse(remoteVersionText, out var remoteVersion))
			{
				return;
			}

			var localVersion = Assembly.GetExecutingAssembly().GetName().Version;
			if (localVersion is null || remoteVersion <= localVersion)
			{
				return;
			}

			// Автоматически устанавливаем только архив с опубликованным SHA-256 digest.
			var asset = release.Assets?.FirstOrDefault(candidate =>
				IsSafeAssetName(candidate.Name)
				&& candidate.Name!.StartsWith("AiChatDesktop-v", StringComparison.OrdinalIgnoreCase)
				&& candidate.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)
				&& !string.IsNullOrWhiteSpace(candidate.BrowserDownloadUrl)
				&& HasValidSha256Digest(candidate.Digest));

			var dispatcher = Current.Dispatcher;

			if (asset is null)
			{
				await dispatcher.InvokeAsync(() =>
				{
					MessageBox.Show(
						$"Доступна новая версия: {FormatVersion(remoteVersion)}\n" +
						$"Текущая версия: {FormatVersion(localVersion)}\n\n" +
						"Автоматическая установка недоступна: в релизе нет ZIP-архива " +
						"с проверяемой SHA-256 контрольной суммой.",
						"Обновление",
						MessageBoxButton.OK,
						MessageBoxImage.Information);
				});

				return;
			}

			await dispatcher.InvokeAsync(() =>
			{
				var dialog = new UpdateDialog(
					FormatVersion(remoteVersion),
					FormatVersion(localVersion))
				{
					Owner = Current.MainWindow
				};

				if (dialog.ShowDialog() != true)
				{
					return;
				}

				_ = RunUpdateAsync(asset, dialog.KeepSettings);
			});
		}
		catch (Exception ex)
		{
			LogUpdate($"Update check failed: {ex}");
		}
	}

	private async Task RunUpdateAsync(GitHubAsset asset, bool keepSettings)
	{
		var appDirectory = GetAppDirectory();
		var progressWindow = new UpdateProgressWindow();

		try
		{
			if (!IsSafeAssetName(asset.Name) || !HasValidSha256Digest(asset.Digest))
			{
				throw new InvalidOperationException("Архив обновления не прошёл предварительную проверку.");
			}

			LogUpdate("=== update start ===");
			LogUpdate($"Current version: {Assembly.GetExecutingAssembly().GetName().Version}");
			LogUpdate($"AppDir: {appDirectory}");
			LogUpdate($"ProcessPath: {Environment.ProcessPath}");
			LogUpdate($"Asset: {asset.Name}, size={asset.Size}");

			progressWindow.Show();

			var workDirectory = Path.Combine(Path.GetTempPath(), "AiChatDesktopUpdate");
			var stagingDirectory = Path.Combine(workDirectory, "staging");
			var zipPath = Path.Combine(workDirectory, asset.Name!);

			if (Directory.Exists(workDirectory))
			{
				Directory.Delete(workDirectory, recursive: true);
			}

			Directory.CreateDirectory(workDirectory);
			Directory.CreateDirectory(stagingDirectory);

			progressWindow.SetStatus("Скачивание обновления...");
			var progress = new Progress<double>(value => progressWindow.SetProgress(value * 0.85));

			await DownloadAsync(asset, zipPath, progress, CancellationToken.None);

			progressWindow.SetStatus("Проверка и распаковка...");
			progressWindow.SetProgress(0.9);

			await Task.Run(() =>
			{
				ExtractValidatedArchive(zipPath, stagingDirectory);
				NormalizeStagingDirectory(stagingDirectory);

				var stagedExe = Path.Combine(stagingDirectory, "AiChatDesktop.exe");
				if (!File.Exists(stagedExe))
				{
					throw new InvalidOperationException(
						"После распаковки AiChatDesktop.exe не найден в корне staging.");
				}

				var fileVersion = FileVersionInfo.GetVersionInfo(stagedExe);
				LogUpdate(
					$"Staged exe: FileVersion={fileVersion.FileVersion}, ProductVersion={fileVersion.ProductVersion}");

				// Совместимость с релизами, в которых settings.json ещё входил в ZIP.
				var archiveSettings = Path.Combine(stagingDirectory, SettingsFileName);
				var templateSettings = Path.Combine(stagingDirectory, SettingsTemplateFileName);

				if (File.Exists(archiveSettings))
				{
					if (File.Exists(templateSettings))
					{
						File.Delete(templateSettings);
					}

					File.Move(archiveSettings, templateSettings);
				}
			});

			progressWindow.SetStatus("Запуск установки...");
			progressWindow.SetProgress(1.0);

			var markerPath = Path.Combine(appDirectory, PendingMarkerFileName);
			var marker = new JsonObject { ["keepSettings"] = keepSettings };

			AtomicFile.WriteAllText(markerPath, marker.ToJsonString());

			LogUpdate($"Marker written: {markerPath}, keepSettings={keepSettings}");

			LaunchUpdater(Environment.ProcessId, stagingDirectory, appDirectory);
		}
		catch (Exception ex)
		{
			LogUpdate($"Update install error: {ex}");

			progressWindow.Close();

			MessageBox.Show(
				$"Не удалось установить обновление:\n{ex.Message}",
				"Ошибка обновления",
				MessageBoxButton.OK,
				MessageBoxImage.Error);
		}
	}

	private static async Task DownloadAsync(
		GitHubAsset asset,
		string zipPath,
		IProgress<double>? progress,
		CancellationToken cancellationToken)
	{
		if (!IsSafeAssetName(asset.Name) || !HasValidSha256Digest(asset.Digest))
		{
			throw new InvalidOperationException(
				"У архива отсутствует корректная SHA-256 контрольная сумма.");
		}

		if (asset.Size <= 0 || asset.Size > MaxUpdateArchiveBytes)
		{
			throw new InvalidOperationException("Размер архива обновления недопустим.");
		}

		if (!Uri.TryCreate(asset.BrowserDownloadUrl, UriKind.Absolute, out var downloadUri)
			|| downloadUri.Scheme != Uri.UriSchemeHttps
			|| !string.Equals(downloadUri.Host, "github.com", StringComparison.OrdinalIgnoreCase)
			|| !downloadUri.AbsolutePath.StartsWith(
				$"/{Owner}/{Repo}/releases/download/",
				StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException(
				"URL архива обновления не является доверенной HTTPS-ссылкой GitHub Releases.");
		}

		using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
		http.DefaultRequestHeaders.UserAgent.TryParseAdd("AiChatDesktop");

		using var response = await http.GetAsync(
			downloadUri,
			HttpCompletionOption.ResponseHeadersRead,
			cancellationToken).ConfigureAwait(false);

		response.EnsureSuccessStatusCode();

		var finalUri = response.RequestMessage?.RequestUri;
		if (finalUri is null || finalUri.Scheme != Uri.UriSchemeHttps)
		{
			throw new InvalidOperationException("Сервер перенаправил загрузку на небезопасный URL.");
		}

		var contentLength = response.Content.Headers.ContentLength;
		if (contentLength.HasValue
			&& (contentLength.Value > MaxUpdateArchiveBytes || contentLength.Value != asset.Size))
		{
			throw new InvalidOperationException(
				"Размер скачиваемого архива не совпадает с размером релиза GitHub.");
		}

		await using (var source = await response.Content.ReadAsStreamAsync(cancellationToken)
						 .ConfigureAwait(false))
		await using (var target = new FileStream(
			zipPath,
			FileMode.CreateNew,
			FileAccess.Write,
			FileShare.None,
			bufferSize: 81920,
			options: FileOptions.Asynchronous | FileOptions.WriteThrough))
		{
			var buffer = new byte[81920];
			long totalRead = 0;
			int read;

			while ((read = await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
			{
				totalRead = checked(totalRead + read);

				if (totalRead > MaxUpdateArchiveBytes || totalRead > asset.Size)
				{
					throw new InvalidOperationException(
						"Размер скачиваемого архива превысил допустимый предел.");
				}

				await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken)
					.ConfigureAwait(false);

				progress?.Report((double)totalRead / asset.Size);
			}

			await target.FlushAsync(cancellationToken).ConfigureAwait(false);
			target.Flush(flushToDisk: true);

			if (totalRead != asset.Size)
			{
				throw new InvalidOperationException("Скачанный архив имеет неполный размер.");
			}
		}

		var expectedDigest = asset.Digest!["sha256:".Length..].ToLowerInvariant();
		var actualDigest = ComputeSha256(zipPath);

		if (!string.Equals(expectedDigest, actualDigest, StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException(
				"SHA-256 скачанного обновления не совпадает с digest GitHub Releases.");
		}
	}

	private static void ExtractValidatedArchive(string zipPath, string stagingDirectory)
	{
		Directory.CreateDirectory(stagingDirectory);

		var stagingRoot = Path.GetFullPath(stagingDirectory)
			.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

		var stagingPrefix = stagingRoot + Path.DirectorySeparatorChar;
		var seenEntries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		long totalExpandedBytes = 0;

		using var archive = ZipFile.OpenRead(zipPath);

		if (archive.Entries.Count == 0 || archive.Entries.Count > MaxUpdateArchiveEntries)
		{
			throw new InvalidDataException("Количество файлов в архиве обновления недопустимо.");
		}

		foreach (var entry in archive.Entries)
		{
			var normalizedName = entry.FullName.Replace('\\', '/');

			if (string.IsNullOrWhiteSpace(normalizedName)
				|| normalizedName.StartsWith("/", StringComparison.Ordinal)
				|| Path.IsPathRooted(normalizedName)
				|| normalizedName.Contains(':'))
			{
				throw new InvalidDataException(
					$"В архиве обнаружен недопустимый путь: {entry.FullName}");
			}

			var pathWithoutTrailingSlash = normalizedName.EndsWith("/", StringComparison.Ordinal)
				? normalizedName[..^1]
				: normalizedName;

			var segments = pathWithoutTrailingSlash.Split('/');

			if (segments.Length == 0
				|| segments.Any(segment => string.IsNullOrWhiteSpace(segment)
										   || segment is "." or ".."
										   || segment.EndsWith(' ')
										   || segment.EndsWith('.'))
				|| segments.Any(IsWindowsReservedPathSegment))
			{
				throw new InvalidDataException(
					$"В архиве обнаружен небезопасный путь: {entry.FullName}");
			}

			var entryKey = normalizedName.TrimEnd('/');

			if (!seenEntries.Add(entryKey))
			{
				throw new InvalidDataException(
					$"В архиве повторяется путь: {entry.FullName}");
			}

			var destinationPath = Path.GetFullPath(Path.Combine(
				stagingRoot,
				normalizedName.Replace('/', Path.DirectorySeparatorChar)));

			if (!destinationPath.StartsWith(stagingPrefix, StringComparison.OrdinalIgnoreCase))
			{
				throw new InvalidDataException(
					$"Путь архива выходит за каталог staging: {entry.FullName}");
			}

			// Запрещаем Unix symbolic links и Windows reparse points в архиве.
			var unixFileType = (entry.ExternalAttributes >> 16) & 0xF000;
			var windowsAttributes = (FileAttributes)(entry.ExternalAttributes & 0xFFFF);

			if (unixFileType == 0xA000
				|| (windowsAttributes & FileAttributes.ReparsePoint) != 0)
			{
				throw new InvalidDataException(
					$"Символические ссылки в обновлении не поддерживаются: {entry.FullName}");
			}

			var isDirectory = normalizedName.EndsWith("/", StringComparison.Ordinal);

			if (!isDirectory)
			{
				if (entry.Length < 0 || entry.Length > MaxUpdateArchiveBytes)
				{
					throw new InvalidDataException(
						$"Размер файла в архиве недопустим: {entry.FullName}");
				}

				totalExpandedBytes = checked(totalExpandedBytes + entry.Length);

				if (totalExpandedBytes > MaxExtractedUpdateBytes)
				{
					throw new InvalidDataException(
						"Распакованный размер обновления превышает допустимый предел.");
				}
			}
		}

		archive.ExtractToDirectory(stagingDirectory, overwriteFiles: false);
	}

	private static bool IsSafeAssetName(string? name)
	{
		return !string.IsNullOrWhiteSpace(name)
			&& name is not "." and not ".."
			&& string.Equals(name, Path.GetFileName(name), StringComparison.Ordinal)
			&& !name.Contains(Path.DirectorySeparatorChar)
			&& !name.Contains(Path.AltDirectorySeparatorChar)
			&& !name.Any(char.IsControl)
			&& name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
	}

	private static bool IsWindowsReservedPathSegment(string segment)
	{
		var nameWithoutExtension = segment.Split('.', 2)[0].TrimEnd(' ', '.');

		if (nameWithoutExtension.Equals("CON", StringComparison.OrdinalIgnoreCase)
			|| nameWithoutExtension.Equals("PRN", StringComparison.OrdinalIgnoreCase)
			|| nameWithoutExtension.Equals("AUX", StringComparison.OrdinalIgnoreCase)
			|| nameWithoutExtension.Equals("NUL", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}

		if (nameWithoutExtension.Length == 4
			&& (nameWithoutExtension.StartsWith("COM", StringComparison.OrdinalIgnoreCase)
				|| nameWithoutExtension.StartsWith("LPT", StringComparison.OrdinalIgnoreCase))
			&& nameWithoutExtension[3] is >= '1' and <= '9')
		{
			return true;
		}

		return false;
	}

	private static bool HasValidSha256Digest(string? digest)
	{
		if (digest is null || !digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}

		var hash = digest["sha256:".Length..];
		return hash.Length == 64 && hash.All(Uri.IsHexDigit);
	}

	/// <summary>
	/// Если exe лежит во вложенной папке архива, переносит её содержимое
	/// в корень staging. Перед вызовом архив уже проверен и распакован.
	/// </summary>
	private static void NormalizeStagingDirectory(string stagingDirectory)
	{
		var exePath = Directory.GetFiles(
				stagingDirectory,
				"AiChatDesktop.exe",
				SearchOption.AllDirectories)
			.FirstOrDefault();

		if (exePath is null)
		{
			throw new InvalidOperationException(
				"В архиве обновления не найден AiChatDesktop.exe.");
		}

		var exeDirectory = Path.GetDirectoryName(exePath)!;

		var stagingFull = Path.GetFullPath(stagingDirectory)
			.TrimEnd(Path.DirectorySeparatorChar);

		var exeDirectoryFull = Path.GetFullPath(exeDirectory)
			.TrimEnd(Path.DirectorySeparatorChar);

		if (string.Equals(
			stagingFull,
			exeDirectoryFull,
			StringComparison.OrdinalIgnoreCase))
		{
			return;
		}

		LogUpdate(
			$"Обнаружена вложенная папка в архиве: {exeDirectory}. Поднимаем содержимое в корень staging.");

		foreach (var entry in Directory.GetFileSystemEntries(exeDirectory))
		{
			var name = Path.GetFileName(entry);
			var destination = Path.Combine(stagingDirectory, name);

			if (Directory.Exists(destination))
			{
				Directory.Delete(destination, recursive: true);
			}
			else if (File.Exists(destination))
			{
				File.Delete(destination);
			}

			if (Directory.Exists(entry))
			{
				Directory.Move(entry, destination);
			}
			else
			{
				File.Move(entry, destination);
			}
		}

		var current = exeDirectory;

		while (!string.Equals(
				   Path.GetFullPath(current).TrimEnd(Path.DirectorySeparatorChar),
				   stagingFull,
				   StringComparison.OrdinalIgnoreCase))
		{
			if (Directory.Exists(current)
				&& !Directory.EnumerateFileSystemEntries(current).Any())
			{
				var parent = Path.GetDirectoryName(current);
				Directory.Delete(current);

				if (parent is null)
				{
					break;
				}

				current = parent;
			}
			else
			{
				break;
			}
		}

		if (!File.Exists(Path.Combine(stagingDirectory, "AiChatDesktop.exe")))
		{
			throw new InvalidOperationException(
				"После нормализации AiChatDesktop.exe не оказался в корне staging.");
		}
	}

	private static string ComputeSha256(string path)
	{
		using var sha256 = SHA256.Create();
		using var stream = File.OpenRead(path);

		return Convert.ToHexString(sha256.ComputeHash(stream)).ToLowerInvariant();
	}

	private static void LaunchUpdater(
		int currentPid,
		string stagingDirectory,
		string appDirectory)
	{
		var exePath = Environment.ProcessPath
			?? Path.Combine(appDirectory, "AiChatDesktop.exe");

		var exeName = Path.GetFileName(exePath);
		var workDirectory = Path.GetDirectoryName(stagingDirectory)!;
		var scriptPath = Path.Combine(workDirectory, "apply_update.ps1");

		if (!File.Exists(Path.Combine(stagingDirectory, "AiChatDesktop.exe")))
		{
			throw new InvalidOperationException(
				"В staging отсутствует AiChatDesktop.exe — обновление отменено.");
		}

		var script = $$"""
            $ErrorActionPreference = 'Continue'
            $pidToWait = {{currentPid}}
            $staging   = '{{stagingDirectory.Replace("'", "''")}}'
            $appDir    = '{{appDirectory.Replace("'", "''")}}'
            $exeName   = '{{exeName.Replace("'", "''")}}'

            $log      = Join-Path $env:TEMP 'AiChatDesktop_update_ps.log'
            $roboLog  = Join-Path $env:TEMP 'AiChatDesktop_robocopy.log'

            "=== $(Get-Date -Format o) PS updater start ===" | Out-File $log -Append -Encoding UTF8
            "pidToWait=$pidToWait staging=$staging appDir=$appDir exeName=$exeName" | Out-File $log -Append -Encoding UTF8

            try { Wait-Process -Id $pidToWait -Timeout 60 -ErrorAction SilentlyContinue } catch { }
            if (Get-Process -Id $pidToWait -ErrorAction SilentlyContinue) {
                "ERROR: application process is still running; refusing to copy files." | Out-File $log -Append -Encoding UTF8
                exit 98
            }

            # Шаблон настроек передаём отдельно: пользовательский settings.json
            # не перезаписывается файлами релиза.
            $template = Join-Path $staging 'settings.template.json'
            if (Test-Path -LiteralPath $template -PathType Leaf) {
                try {
                    Copy-Item -LiteralPath $template -Destination (Join-Path $appDir 'settings.template.json') -Force -ErrorAction Stop
                } catch {
                    "ERROR: failed to copy settings template: $_" | Out-File $log -Append -Encoding UTF8
                    exit 96
                }
            }

            # Пользовательские settings, база данных, DPAPI-ключ и резервные файлы
            # никогда не заменяются файлами из архива обновления.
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

		File.WriteAllText(
			scriptPath,
			script,
			new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

		LogUpdate($"Starting PowerShell updater: {scriptPath}");

		Process.Start(new ProcessStartInfo
		{
			FileName = "powershell.exe",
			Arguments = $"-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"{scriptPath}\"",
			UseShellExecute = false,
			CreateNoWindow = true
		});

		Current.Shutdown();
	}

	private static void ApplyPendingSettingsMerge()
	{
		var appDirectory = GetAppDirectory();
		var markerPath = Path.Combine(appDirectory, PendingMarkerFileName);

		if (!File.Exists(markerPath))
		{
			return;
		}

		var settingsPath = Path.Combine(appDirectory, SettingsFileName);
		var templatePath = Path.Combine(appDirectory, SettingsTemplateFileName);

		try
		{
			var markerJson = JsonNode.Parse(File.ReadAllText(markerPath));
			var keepSettings = markerJson?["keepSettings"]?.GetValue<bool>() ?? true;

			if (File.Exists(templatePath))
			{
				if (keepSettings && File.Exists(settingsPath))
				{
					SettingsMerger.MergeFiles(settingsPath, templatePath, settingsPath);
					LogUpdate("Settings merged with template.");
				}
				else
				{
					AtomicFile.WriteAllText(settingsPath, File.ReadAllText(templatePath));
					LogUpdate("Settings replaced by template (keepSettings=false or no old settings).");
				}
			}
		}
		catch (Exception ex)
		{
			LogUpdate($"Settings merge error: {ex}");
		}
		finally
		{
			try { File.Delete(markerPath); } catch { }
			try
			{
				if (File.Exists(templatePath))
				{
					File.Delete(templatePath);
				}
			}
			catch
			{
				// Ошибка очистки временного шаблона не должна прерывать запуск.
			}
		}
	}

	private static void LogUpdate(string message)
	{
		try
		{
			var path = Path.Combine(Path.GetTempPath(), "AiChatDesktop_update.log");

			File.AppendAllText(
				path,
				$"[{DateTime.Now:O}] {message}{Environment.NewLine}");
		}
		catch
		{
			// Диагностический лог не должен нарушать работу приложения.
		}
	}

	private static string GetAppDirectory() =>
		AppContext.BaseDirectory.TrimEnd(
			Path.DirectorySeparatorChar,
			Path.AltDirectorySeparatorChar);

	private static string FormatVersion(Version version) =>
		version.Build >= 0
			? $"{version.Major}.{version.Minor}.{version.Build}"
			: $"{version.Major}.{version.Minor}";
}

/// <summary>Модель релиза GitHub API.</summary>
public class GitHubRelease
{
	[JsonPropertyName("tag_name")]
	public string? TagName { get; set; }

	[JsonPropertyName("assets")]
	public List<GitHubAsset>? Assets { get; set; }
}

/// <summary>Ассет (файл) релиза GitHub API.</summary>
public class GitHubAsset
{
	[JsonPropertyName("name")]
	public string? Name { get; set; }

	[JsonPropertyName("browser_download_url")]
	public string? BrowserDownloadUrl { get; set; }

	[JsonPropertyName("size")]
	public long Size { get; set; }

	[JsonPropertyName("digest")]
	public string? Digest { get; set; }
}

/// <summary>
/// Слияние JSON настроек: старые пользовательские значения имеют приоритет,
/// отсутствующие ключи берутся из шаблона новой версии.
/// </summary>
public static class SettingsMerger
{
	public static JsonNode Merge(JsonNode oldSettings, JsonNode templateSettings)
	{
		if (oldSettings is JsonObject oldObject
			&& templateSettings is JsonObject templateObject)
		{
			var result = new JsonObject();

			foreach (var pair in oldObject)
			{
				result[pair.Key] = pair.Value?.DeepClone();
			}

			foreach (var pair in templateObject)
			{
				if (!result.ContainsKey(pair.Key))
				{
					result[pair.Key] = pair.Value?.DeepClone();
				}
				else if (result[pair.Key] is JsonObject oldChild
						 && pair.Value is JsonObject templateChild)
				{
					result[pair.Key] = Merge(oldChild, templateChild);
				}
			}

			return result;
		}

		return oldSettings.DeepClone();
	}

	public static void MergeFiles(
		string oldPath,
		string templatePath,
		string outputPath)
	{
		var oldJson = JsonNode.Parse(File.ReadAllText(oldPath))
			?? throw new InvalidOperationException("Пустой старый settings.json.");

		var templateJson = JsonNode.Parse(File.ReadAllText(templatePath))
			?? throw new InvalidOperationException("Пустой шаблон settings.json.");

		var merged = Merge(oldJson, templateJson);

		var json = merged.ToJsonString(
			new JsonSerializerOptions { WriteIndented = true });

		AtomicFile.WriteAllText(outputPath, json);
	}
}

/// <summary>Диалог подтверждения обновления с чекбоксом сохранения настроек.</summary>
internal sealed class UpdateDialog : Window
{
	private readonly CheckBox _keepSettingsCheckBox;

	public bool KeepSettings => _keepSettingsCheckBox.IsChecked == true;

	public UpdateDialog(string remoteVersion, string currentVersion)
	{
		Title = "Обновление";
		Width = 420;
		SizeToContent = SizeToContent.Height;
		WindowStartupLocation = WindowStartupLocation.CenterOwner;
		ResizeMode = ResizeMode.NoResize;

		var message = new TextBlock
		{
			Text = $"Доступна новая версия: {remoteVersion}\nТекущая версия: {currentVersion}",
			FontSize = 15,
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(0, 0, 0, 12)
		};

		_keepSettingsCheckBox = new CheckBox
		{
			Content = "Сохранить пользовательские настройки",
			IsChecked = true,
			Margin = new Thickness(0, 0, 0, 16)
		};

		var laterButton = new Button
		{
			Content = "Позже",
			Width = 90,
			Margin = new Thickness(0, 0, 8, 0),
			IsCancel = true
		};

		var updateButton = new Button
		{
			Content = "Обновить",
			Width = 100,
			IsDefault = true
		};

		updateButton.Click += (_, _) => DialogResult = true;

		var buttons = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right
		};

		buttons.Children.Add(laterButton);
		buttons.Children.Add(updateButton);

		var panel = new StackPanel { Margin = new Thickness(20) };

		panel.Children.Add(message);
		panel.Children.Add(_keepSettingsCheckBox);
		panel.Children.Add(buttons);

		Content = panel;
	}
}

/// <summary>Окно прогресса скачивания и установки обновления.</summary>
internal sealed class UpdateProgressWindow : Window
{
	private readonly TextBlock _statusText;
	private readonly ProgressBar _progressBar;

	public UpdateProgressWindow()
	{
		Title = "Обновление";
		Width = 380;
		Height = 130;
		ResizeMode = ResizeMode.NoResize;
		WindowStartupLocation = WindowStartupLocation.CenterOwner;
		Owner = Application.Current?.MainWindow;

		_statusText = new TextBlock
		{
			Text = "Подготовка обновления...",
			Margin = new Thickness(16, 16, 16, 8),
			TextWrapping = TextWrapping.Wrap
		};

		_progressBar = new ProgressBar
		{
			Height = 16,
			Margin = new Thickness(16, 0, 16, 16),
			Minimum = 0,
			Maximum = 1,
			Value = 0
		};

		var panel = new StackPanel();

		panel.Children.Add(_statusText);
		panel.Children.Add(_progressBar);

		Content = panel;
	}

	public void SetStatus(string text) => _statusText.Text = text;

	public void SetProgress(double value) =>
		_progressBar.Value = Math.Clamp(value, 0, 1);
}