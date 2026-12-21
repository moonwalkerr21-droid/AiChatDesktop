using AiChatDesktop.Infrastructure;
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

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
	private const string Owner = "moonwalkerr21-droid";
	private const string Repo = "AiChatDesktop";

	private const string PendingMarkerFileName = "pending_update.json";
	private const string SettingsFileName = "settings.json";
	private const string SettingsTemplateFileName = "settings.template.json";

	private IServiceProvider? _serviceProvider;

	protected override void OnStartup(StartupEventArgs e)
	{
		base.OnStartup(e);

		ApplyPendingSettingsMerge();

		var services = new ServiceCollection();
		services.AddApplicationServices();
		_serviceProvider = services.BuildServiceProvider();

		var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
		mainWindow.Show();

		_ = CheckForUpdatesAsync();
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
				return;

			var remoteVersionStr = release.TagName.TrimStart('v', 'V');
			if (!Version.TryParse(remoteVersionStr, out var remoteVersion))
				return;

			var localVersion = Assembly.GetExecutingAssembly().GetName().Version;
			if (localVersion is null)
				return;

			if (remoteVersion <= localVersion)
				return;

			var asset = release.Assets?.FirstOrDefault(a =>
				a.Name is not null &&
				a.Name.StartsWith("AiChatDesktop-v", StringComparison.OrdinalIgnoreCase) &&
				a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) &&
				!string.IsNullOrWhiteSpace(a.BrowserDownloadUrl));

			var dispatcher = Current.Dispatcher;

			if (asset is null)
			{
				await dispatcher.InvokeAsync(() =>
				{
					MessageBox.Show(
						$"Доступна новая версия: {FormatVersion(remoteVersion)}\nТекущая версия: {FormatVersion(localVersion)}",
						"Обновление",
						MessageBoxButton.OK,
						MessageBoxImage.Information);
				});
				return;
			}

			await dispatcher.InvokeAsync(() =>
			{
				var dialog = new UpdateDialog(FormatVersion(remoteVersion), FormatVersion(localVersion))
				{
					Owner = Current.MainWindow
				};

				if (dialog.ShowDialog() != true)
					return;

				_ = RunUpdateAsync(asset, dialog.KeepSettings);
			});
		}
		catch { }
	}

	private async Task RunUpdateAsync(GitHubAsset asset, bool keepSettings)
	{
		var appDir = GetAppDirectory();
		var progressWindow = new UpdateProgressWindow();

		try
		{
			progressWindow.Show();

			var workDir = Path.Combine(Path.GetTempPath(), "AiChatDesktopUpdate");
			var stagingDir = Path.Combine(workDir, "staging");
			var zipPath = Path.Combine(workDir, asset.Name!);

			if (Directory.Exists(stagingDir))
				Directory.Delete(stagingDir, true);
			Directory.CreateDirectory(workDir);

			progressWindow.SetStatus("Скачивание обновления...");
			var progress = new Progress<double>(p => progressWindow.SetProgress(p * 0.85));
			await DownloadAsync(asset, zipPath, progress, CancellationToken.None);

			progressWindow.SetStatus("Распаковка...");
			progressWindow.SetProgress(0.9);

			await Task.Run(() =>
			{
				ZipFile.ExtractToDirectory(zipPath, stagingDir, overwriteFiles: true);

				var archiveSettings = Path.Combine(stagingDir, SettingsFileName);
				var templateSettings = Path.Combine(stagingDir, SettingsTemplateFileName);
				if (File.Exists(archiveSettings))
				{
					if (File.Exists(templateSettings))
						File.Delete(templateSettings);
					File.Move(archiveSettings, templateSettings);
				}
			});

			progressWindow.SetStatus("Запуск установки...");
			progressWindow.SetProgress(1.0);

			var markerPath = Path.Combine(appDir, PendingMarkerFileName);
			var marker = new JsonObject { ["keepSettings"] = keepSettings };
			File.WriteAllText(markerPath, marker.ToJsonString());

			LaunchUpdater(Environment.ProcessId, stagingDir, appDir);
		}
		catch (Exception ex)
		{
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
		CancellationToken ct)
	{
		using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
		using var response = await http
			.GetAsync(asset.BrowserDownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct)
			.ConfigureAwait(false);
		response.EnsureSuccessStatusCode();

		var total = response.Content.Headers.ContentLength ?? asset.Size;

		await using (var source = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false))
		await using (var target = File.Create(zipPath))
		{
			var buffer = new byte[81920];
			long readTotal = 0;
			int read;

			while ((read = await source.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0)
			{
				await target.WriteAsync(buffer.AsMemory(0, read), ct).ConfigureAwait(false);
				readTotal += read;

				if (total > 0)
					progress?.Report((double)readTotal / total);
			}
		}

		if (!string.IsNullOrWhiteSpace(asset.Digest) &&
			asset.Digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
		{
			var expected = asset.Digest["sha256:".Length..].Trim().ToLowerInvariant();
			var actual = ComputeSha256(zipPath);

			if (!string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase))
				throw new InvalidOperationException("Контрольная сумма скачанного обновления не совпадает.");
		}
	}

	private static string ComputeSha256(string path)
	{
		using var sha = SHA256.Create();
		using var fs = File.OpenRead(path);
		return Convert.ToHexString(sha.ComputeHash(fs)).ToLowerInvariant();
	}

	private static void LaunchUpdater(int currentPid, string stagingDir, string appDir)
	{
		var exePath = Environment.ProcessPath ?? Path.Combine(appDir, "AiChatDesktop.exe");
		var exeName = Path.GetFileName(exePath);
		var workDir = Path.GetDirectoryName(stagingDir)!;
		var ps1Path = Path.Combine(workDir, "apply_update.ps1");

		var script = $$"""
            $pidToWait = {{currentPid}}
            $staging   = '{{stagingDir.Replace("'", "''")}}'
            $appDir    = '{{appDir.Replace("'", "''")}}'
            $exeName   = '{{exeName.Replace("'", "''")}}'

            try { Wait-Process -Id $pidToWait -Timeout 60 -ErrorAction SilentlyContinue } catch {}
            Start-Sleep -Milliseconds 800

            # Копируем всё из staging поверх папки приложения, КРОМЕ settings.json и localdb*
            robocopy $staging $appDir /E /IS /IT /XF settings.json "localdb*" /XD "localdb*" /R:3 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null

            Start-Process -FilePath (Join-Path $appDir $exeName) -WorkingDirectory $appDir

            Start-Sleep -Seconds 1
            Remove-Item -LiteralPath $staging -Recurse -Force -ErrorAction SilentlyContinue
            Remove-Item -LiteralPath $PSScriptRoot -Recurse -Force -ErrorAction SilentlyContinue
            """;

		File.WriteAllText(ps1Path, script, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

		Process.Start(new ProcessStartInfo
		{
			FileName = "powershell.exe",
			Arguments = $"-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"{ps1Path}\"",
			UseShellExecute = false,
			CreateNoWindow = true
		});

		Current.Shutdown();
	}

	private static void ApplyPendingSettingsMerge()
	{
		var appDir = GetAppDirectory();
		var markerPath = Path.Combine(appDir, PendingMarkerFileName);

		if (!File.Exists(markerPath))
			return;

		var settingsPath = Path.Combine(appDir, SettingsFileName);
		var templatePath = Path.Combine(appDir, SettingsTemplateFileName);

		try
		{
			var markerJson = JsonNode.Parse(File.ReadAllText(markerPath));
			var keepSettings = markerJson?["keepSettings"]?.GetValue<bool>() ?? true;

			if (File.Exists(templatePath))
			{
				if (keepSettings && File.Exists(settingsPath))
				{
					SettingsMerger.MergeFiles(settingsPath, templatePath, settingsPath);
				}
				else
				{
					File.Copy(templatePath, settingsPath, overwrite: true);
				}
			}
		}
		catch { }
		finally
		{
			try { File.Delete(markerPath); } catch { }
			try { if (File.Exists(templatePath)) File.Delete(templatePath); } catch { }
		}
	}

	private static string GetAppDirectory() =>
		AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

	private static string FormatVersion(Version v) =>
		v.Build >= 0 ? $"{v.Major}.{v.Minor}.{v.Build}" : $"{v.Major}.{v.Minor}";
}

/// <summary>
/// Модель релиза GitHub API.
/// </summary>
public class GitHubRelease
{
	[JsonPropertyName("tag_name")]
	public string? TagName { get; set; }

	[JsonPropertyName("assets")]
	public List<GitHubAsset>? Assets { get; set; }
}

/// <summary>
/// Ассет (файл) релиза GitHub API.
/// </summary>
public class GitHubAsset
{
	[JsonPropertyName("name")]
	public string? Name { get; set; }

	[JsonPropertyName("browser_download_url")]
	public string? BrowserDownloadUrl { get; set; }

	[JsonPropertyName("size")]
	public long Size { get; set; }

	/// <summary>
	/// Digest в формате "sha256:..." (GitHub отдаёт для новых релизов).
	/// </summary>
	[JsonPropertyName("digest")]
	public string? Digest { get; set; }
}

/// <summary>
/// Слияние JSON настроек: старые значения имеют приоритет,
/// отсутствующие ключи берутся из шаблона новой версии.
/// </summary>
public static class SettingsMerger
{
	public static JsonNode Merge(JsonNode oldSettings, JsonNode templateSettings)
	{
		if (oldSettings is JsonObject oldObj && templateSettings is JsonObject tmplObj)
		{
			var result = new JsonObject();

			foreach (var kv in oldObj)
				result[kv.Key] = kv.Value?.DeepClone();

			foreach (var kv in tmplObj)
			{
				if (!result.ContainsKey(kv.Key))
				{
					result[kv.Key] = kv.Value?.DeepClone();
				}
				else if (result[kv.Key] is JsonObject oldChild &&
						 kv.Value is JsonObject tmplChild)
				{
					result[kv.Key] = Merge(oldChild, tmplChild);
				}
				// иначе: в старом есть значение — оставляем пользовательское
			}

			return result;
		}

		return oldSettings.DeepClone();
	}

	public static void MergeFiles(string oldPath, string templatePath, string outputPath)
	{
		var oldJson = JsonNode.Parse(File.ReadAllText(oldPath))
					  ?? throw new InvalidOperationException("Пустой старый settings.json");
		var templateJson = JsonNode.Parse(File.ReadAllText(templatePath))
						   ?? throw new InvalidOperationException("Пустой шаблон settings.json");

		var merged = Merge(oldJson, templateJson);

		File.WriteAllText(outputPath, merged.ToJsonString(new JsonSerializerOptions
		{
			WriteIndented = true
		}));
	}
}

/// <summary>
/// Диалог подтверждения обновления с чекбоксом сохранения настроек.
/// </summary>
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

/// <summary>
/// Окно прогресса скачивания и установки обновления.
/// </summary>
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

	public void SetProgress(double value) => _progressBar.Value = Math.Clamp(value, 0, 1);
}