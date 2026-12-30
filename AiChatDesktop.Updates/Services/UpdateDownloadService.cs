using AiChatDesktop.Core.Dto;
using AiChatDesktop.Core.Interfaces.Updates;
using AiChatDesktop.Updates.Infrastructure;
using Microsoft.Extensions.Logging;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;

namespace AiChatDesktop.Updates.Services;

/// <summary>
/// Загружает архивы обновлений GitHub Releases и проверяет их целостность.
/// </summary>
public sealed class UpdateDownloadService : IUpdateDownloadService
{
    #region Data
    private readonly HttpClient _httpClient;
    private readonly ILogger<UpdateDownloadService> _logger;
    #endregion

    #region .ctor
    /// <summary>
    /// Инициализирует сервис загрузки обновлений.
    /// </summary>
    /// <param name="httpClient">HTTP-клиент.</param>
    /// <param name="logger">Логгер.</param>
    public UpdateDownloadService(
        HttpClient httpClient,
        ILogger<UpdateDownloadService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }
    #endregion

    #region Public
    /// <inheritdoc />
    public async Task DownloadAsync(
        GitHubAsset asset,
        string zipPath,
        IProgress<double>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(asset);

        if (!UpdateConstants.IsSafeAssetName(asset.Name)
            || !UpdateConstants.HasValidSha256Digest(asset.Digest))
        {
            throw new InvalidOperationException(
                "Архив обновления не прошёл предварительную проверку.");
        }

        if (!UpdateConstants.IsTrustedDownloadUrl(asset.BrowserDownloadUrl))
        {
            throw new InvalidOperationException(
                "URL архива обновления не является доверенной HTTPS-ссылкой GitHub Releases.");
        }

        if (asset.Size <= 0
            || asset.Size > UpdateConstants.MaxUpdateArchiveBytes)
        {
            throw new InvalidOperationException(
                "Размер архива обновления недопустим.");
        }

        var downloadUri = new Uri(asset.BrowserDownloadUrl!);

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            downloadUri);

        request.Headers.UserAgent.ParseAdd("AiChatDesktop");

        using var response = await _httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken)
            .ConfigureAwait(false);

        response.EnsureSuccessStatusCode();

        var finalUri = response.RequestMessage?.RequestUri;

        if (finalUri is null || finalUri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException(
                "Сервер перенаправил загрузку на небезопасный URL.");
        }

        var contentLength = response.Content.Headers.ContentLength;

        if (contentLength.HasValue
            && (contentLength.Value > UpdateConstants.MaxUpdateArchiveBytes
                || contentLength.Value != asset.Size))
        {
            throw new InvalidOperationException(
                "Размер скачиваемого архива не совпадает с размером релиза GitHub.");
        }

        var directory = Path.GetDirectoryName(zipPath);

        if (string.IsNullOrWhiteSpace(directory))
        {
            throw new InvalidOperationException(
                "Не удалось определить каталог для сохранения обновления.");
        }

        Directory.CreateDirectory(directory);

        await using (var source = await response.Content
            .ReadAsStreamAsync(cancellationToken)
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

            while ((read = await source.ReadAsync(
                buffer,
                cancellationToken)
                .ConfigureAwait(false)) > 0)
            {
                totalRead = checked(totalRead + read);

                if (totalRead > UpdateConstants.MaxUpdateArchiveBytes
                    || totalRead > asset.Size)
                {
                    throw new InvalidOperationException(
                        "Размер скачиваемого архива превысил допустимый предел.");
                }

                await target.WriteAsync(
                    buffer.AsMemory(0, read),
                    cancellationToken)
                    .ConfigureAwait(false);

                progress?.Report((double)totalRead / asset.Size);
            }

            await target.FlushAsync(cancellationToken)
                .ConfigureAwait(false);

            target.Flush(flushToDisk: true);

            if (totalRead != asset.Size)
            {
                throw new InvalidOperationException(
                    "Скачанный архив имеет неполный размер.");
            }
        }

        var expectedDigest = asset.Digest!["sha256:".Length..];

        var actualDigest = await ComputeSha256Async(
            zipPath,
            cancellationToken)
            .ConfigureAwait(false);

        if (!string.Equals(
            expectedDigest,
            actualDigest,
            StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "SHA-256 скачанного обновления не совпадает с digest GitHub Releases.");
        }

        _logger.LogInformation(
            "Архив обновления {AssetName} успешно загружен и прошёл проверку SHA-256.",
            asset.Name);
    }
    #endregion

    #region Private
    /// <summary>
    /// Вычисляет SHA-256 файла.
    /// </summary>
    private static async Task<string> ComputeSha256Async(
        string path,
        CancellationToken cancellationToken)
    {
        using var sha256 = SHA256.Create();

        await using var stream = File.OpenRead(path);

        var hash = await sha256.ComputeHashAsync(
            stream,
            cancellationToken)
            .ConfigureAwait(false);

        return Convert.ToHexString(hash).ToLowerInvariant();
    }
    #endregion
}