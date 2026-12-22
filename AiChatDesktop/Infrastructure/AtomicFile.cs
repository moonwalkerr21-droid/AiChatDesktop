using System.IO;
using System.Text;

namespace AiChatDesktop.Infrastructure;

/// <summary>
/// Атомарная запись небольших файлов конфигурации в том же каталоге.
/// </summary>
public static class AtomicFile
{
	public static void WriteAllText(string path, string contents, Encoding? encoding = null)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(path);
		ArgumentNullException.ThrowIfNull(contents);

		var fullPath = Path.GetFullPath(path);
		var directory = Path.GetDirectoryName(fullPath);
		if (directory == null)
		{
			throw new InvalidOperationException("Не удалось определить каталог целевого файла.");
		}

		Directory.CreateDirectory(directory);

		var temporaryPath = Path.Combine(directory, $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");

		try
		{
			using (var stream = new FileStream(
				temporaryPath,
				FileMode.CreateNew,
				FileAccess.Write,
				FileShare.None,
				bufferSize: 4096,
				options: FileOptions.WriteThrough))
			{
				using (var writer = new StreamWriter(
					stream,
					encoding ?? new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
					bufferSize: 4096,
					leaveOpen: true))
				{
					writer.Write(contents);
					writer.Flush();
				}

				stream.Flush(flushToDisk: true);
			}

			if (File.Exists(fullPath))
			{
				File.Replace(
					temporaryPath,
					fullPath,
					destinationBackupFileName: null,
					ignoreMetadataErrors: true);
			}
			else
			{
				File.Move(temporaryPath, fullPath);
			}
		}
		finally
		{
			try
			{
				if (File.Exists(temporaryPath))
				{
					File.Delete(temporaryPath);
				}
			}
			catch {}
		}
	}
}