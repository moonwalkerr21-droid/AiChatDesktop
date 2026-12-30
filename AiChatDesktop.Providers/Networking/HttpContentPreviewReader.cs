using System.Text;

namespace AiChatDesktop.Providers.Networking
{
	/// <summary>
	/// Предоставляет возможность чтения ограниченного фрагмента HTTP-ответа.
	/// </summary>
	internal static class HttpContentPreviewReader
	{
		#region Data
		#region Consts
		private const int MaximumPreviewCharacters = 4096;
		#endregion
		#endregion

		#region Public
		/// <summary>
		/// Читает ограниченный фрагмент содержимого HTTP-ответа.
		/// </summary>
		/// <param name="content">Содержимое HTTP-ответа.</param>
		/// <param name="cancellationToken">Токен отмены.</param>
		/// <returns>Фрагмент ответа длиной не более 4096 символов.</returns>
		public static async Task<string> ReadPreviewAsync(
			HttpContent content,
			CancellationToken cancellationToken
		)
		{
			ArgumentNullException.ThrowIfNull(content);

			using (var stream = await content.ReadAsStreamAsync(cancellationToken)
				.ConfigureAwait(false))
			{
				using (var reader = new StreamReader(
					stream,
					Encoding.UTF8,
					detectEncodingFromByteOrderMarks: true))
				{
					var buffer = new char[MaximumPreviewCharacters + 1];
					var totalRead = 0;

					while (totalRead < buffer.Length)
					{
						var read = await reader.ReadAsync(
							buffer.AsMemory(totalRead),
							cancellationToken)
							.ConfigureAwait(false);

						if (read == 0)
						{
							break;
						}

						totalRead += read;
					}

					if (totalRead == 0)
					{
						return "Сервер не вернул описание ошибки.";
					}

					var previewLength = Math.Min(totalRead, MaximumPreviewCharacters);
					var preview = new string(buffer, 0, previewLength).Trim();

					if (totalRead > MaximumPreviewCharacters)
					{
						preview += "… [ответ сокращён]";
					}

					if (string.IsNullOrEmpty(preview))
					{
						return "Сервер вернул пустое описание ошибки.";
					}

					return preview;
				}
			}
		}
		#endregion
	}
}
