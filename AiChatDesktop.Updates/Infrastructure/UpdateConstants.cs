using System.IO;

namespace AiChatDesktop.Updates.Infrastructure
{
	/// <summary>
	/// Содержит общие константы и проверки для механизма обновлений.
	/// </summary>
	public static class UpdateConstants
	{
		#region Data
		#region Consts
		/// <summary>
		/// Задаёт владельца репозитория.
		/// </summary>
		public const string Owner = "moonwalkerr21-droid";

		/// <summary>
		/// Задаёт имя репозитория.
		/// </summary>
		public const string Repository = "AiChatDesktop";

		/// <summary>
		/// Задаёт имя маркера ожидающего обновления.
		/// </summary>
		public const string PendingMarkerFileName = "pending_update.json";

		/// <summary>
		/// Задаёт имя файла настроек.
		/// </summary>
		public const string SettingsFileName = "settings.json";

		/// <summary>
		/// Задаёт имя шаблона настроек.
		/// </summary>
		public const string SettingsTemplateFileName = "settings.template.json";

		/// <summary>
		/// Ограничивает размер загружаемого архива в байтах.
		/// </summary>
		public const long MaxUpdateArchiveBytes = 512L * 1024 * 1024;

		/// <summary>
		/// Ограничивает суммарный размер распакованных файлов в байтах.
		/// </summary>
		public const long MaxExtractedUpdateBytes = 1024L * 1024 * 1024;

		/// <summary>
		/// Ограничивает количество записей архива.
		/// </summary>
		public const int MaxUpdateArchiveEntries = 10_000;
		#endregion
		#endregion

		#region Public
		/// <summary>
		/// Проверяет допустимость имени файла релиза.
		/// </summary>
		/// <param name="name">Имя файла.</param>
		public static bool IsSafeAssetName(string? name)
		{
			return !string.IsNullOrWhiteSpace(name)
				&& name is not "." and not ".."
				&& string.Equals(name, Path.GetFileName(name), StringComparison.Ordinal)
				&& !name.Contains(Path.DirectorySeparatorChar)
				&& !name.Contains(Path.AltDirectorySeparatorChar)
				&& !name.Any(char.IsControl)
				&& name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
		}

		/// <summary>
		/// Проверяет формат SHA-256 digest GitHub Releases.
		/// </summary>
		/// <param name="digest">Контрольная сумма из метаданных релиза.</param>
		public static bool HasValidSha256Digest(string? digest)
		{
			if (digest is null
				|| !digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}

			var hash = digest["sha256:".Length..];

			return hash.Length == 64
				&& hash.All(Uri.IsHexDigit);
		}

		/// <summary>
		/// Проверяет, что URL загрузки ведёт к релизу нужного GitHub-репозитория.
		/// </summary>
		/// <param name="value">Проверяемый адрес загрузки.</param>
		public static bool IsTrustedDownloadUrl(string? value)
		{
			return Uri.TryCreate(value, UriKind.Absolute, out var uri)
				&& uri.Scheme == Uri.UriSchemeHttps
				&& string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase)
				&& uri.AbsolutePath.StartsWith(
					$"/{Owner}/{Repository}/releases/download/",
					StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Форматирует версию приложения без дополнительного номера сборки.
		/// </summary>
		/// <param name="version">Версия приложения.</param>
		public static string FormatVersion(Version version)
		{
			return version.Build >= 0
				? $"{version.Major}.{version.Minor}.{version.Build}"
				: $"{version.Major}.{version.Minor}";
		}
		#endregion
	}
}
