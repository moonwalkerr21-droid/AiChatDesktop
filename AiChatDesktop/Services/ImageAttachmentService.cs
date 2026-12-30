using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using AiChatDesktop.Core.Models;

namespace AiChatDesktop.Services
{
	/// <summary>
	/// Подготовка фотографий и скриншотов для истории и отправки модели.
	/// </summary>
	public static class ImageAttachmentService
	{
		#region Data
		#region Consts
		private const int MaxSourceBytes = 25 * 1024 * 1024;

		private const int MaxSide = 2048;

		private const long MaxPixels = 40_000_000;
		#endregion
		#endregion

		#region Public
		/// <summary>
		/// Проверяет поддержку расширения изображения.
		/// </summary>
		/// <param name="path">Путь к файлу изображения.</param>
		public static bool Supports(string path)
		{
			return Path.GetExtension(path).ToLowerInvariant()
			is ".png" or ".jpg" or ".jpeg";
		}

		/// <summary>
		/// Асинхронно читает и подготавливает изображение из файла.
		/// </summary>
		/// <param name="path">Путь к файлу изображения.</param>
		/// <param name="token">Токен отмены.</param>
		public static Task<Attachment> FromFileAsync(
			string path,
			CancellationToken token = default
		)
		{
			return Task.Run(
				() =>
				{
					if (!Supports(path))
					{
						throw new InvalidDataException(
							"Выберите PNG или JPEG.");
					}

					using (var stream = File.OpenRead(path))
					{
						if (stream.Length is <= 0 or > MaxSourceBytes)
						{
							throw new InvalidDataException(
								"Пустой файл или размер превышает 25 МБ.");
						}

						var png = Path.GetExtension(path)
							.Equals(".png", StringComparison.OrdinalIgnoreCase);

						const BitmapCreateOptions options =
							BitmapCreateOptions.IgnoreColorProfile;

						const BitmapCacheOption cache =
							BitmapCacheOption.OnDemand;

						BitmapDecoder decoder = png
							? new PngBitmapDecoder(stream, options, cache)
							: new JpegBitmapDecoder(stream, options, cache);

						var frame = decoder.Frames[0];

						Validate(frame);

						var orientation = png
							? 1
							: GetOrientation(frame);

						return Prepare(
							frame,
							Path.GetFileName(path),
							png,
							orientation,
							token);
					}
				},
				token);
		}

		/// <summary>
		/// Получает изображение из буфера обмена.
		/// Вызывается из UI-потока.
		/// </summary>
		/// <param name="token">Токен отмены.</param>
		public static Task<Attachment>? FromClipboardAsync(
			CancellationToken token = default
		)
		{
			if (!Clipboard.ContainsImage()
				|| Clipboard.GetImage() is not { } source)
			{
				return null;
			}

			Validate(source);

			if (!source.IsFrozen)
			{
				source.Freeze();
			}

			var name = $"Снимок-{DateTime.Now:yyyyMMdd-HHmmss-fff}.png";

			return Task.Run(
				() =>
				{
					var bitmap = new FormatConvertedBitmap(
						source,
						PixelFormats.Bgr32,
						null,
						0);

					return Prepare(
						bitmap,
						name,
						true,
						1,
						token);
				},
				token);
		}

		/// <summary>
		/// Декодирует изображение для отображения в интерфейсе.
		/// </summary>
		/// <param name="bytes">Бинарные данные изображения.</param>
		/// <param name="maxSide">Максимальный размер стороны.</param>
		/// <returns>Подготовленное изображение WPF.</returns>
		public static BitmapSource Decode(
			byte[] bytes,
			int maxSide = MaxSide
		)
		{
			ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxSide);

			if (bytes.Length is <= 0 or > Attachment.MaxImageBytes)
			{
				throw new InvalidDataException(
					"Некорректный размер изображения.");
			}

			using (var stream = new MemoryStream(
				bytes,
				writable: false))
			{
				var frame = BitmapFrame.Create(
					stream,
					BitmapCreateOptions.IgnoreColorProfile,
					BitmapCacheOption.OnDemand);

				Validate(frame);

				var bitmap = Resize(frame, maxSide);

				var copy = new WriteableBitmap(bitmap);

				copy.Freeze();

				return copy;
			}
		}
		#endregion

		#region Private
		/// <summary>
		/// Проверяет допустимые размеры изображения.
		/// </summary>
		private static void Validate(BitmapSource source)
		{
			var width = source.PixelWidth;
			var height = source.PixelHeight;

			if (width is <= 0 or > 16384
				|| height is <= 0 or > 16384
				|| (long)width * height > MaxPixels)
			{
				throw new InvalidDataException(
					"Изображение слишком большое. Уменьшите его до 40 Мп и 16 384 пикселей по стороне.");
			}
		}

		/// <summary>
		/// Получает ориентацию фотографии из EXIF.
		/// </summary>
		private static int GetOrientation(BitmapFrame frame)
		{
			try
			{
				if (frame.Metadata is BitmapMetadata metadata
					&& metadata.GetQuery("/app1/ifd/{ushort=274}") is ushort value)
				{
					return value;
				}
			}
			catch (NotSupportedException)
			{
				return 1;
			}

			return 1;
		}

		/// <summary>
		/// Уменьшает изображение с сохранением пропорций.
		/// </summary>
		private static BitmapSource Resize(
			BitmapSource source,
			int maxSide
		)
		{
			var side = Math.Max(
				source.PixelWidth,
				source.PixelHeight);

			if (side <= maxSide)
			{
				return source;
			}

			var scale = (double)maxSide / side;

			return new TransformedBitmap(
				source,
				new ScaleTransform(scale, scale));
		}

		/// <summary>
		/// Применяет поворот и отражение согласно EXIF.
		/// </summary>
		private static BitmapSource Orient(
			BitmapSource source,
			int orientation
		)
		{
			Transform? transform = orientation switch
			{
				2 => new ScaleTransform(-1, 1),

				3 => new RotateTransform(180),

				4 => new ScaleTransform(1, -1),

				5 => new MatrixTransform(0, 1, 1, 0, 0, 0),

				6 => new RotateTransform(90),

				7 => new MatrixTransform(0, -1, -1, 0, 0, 0),

				8 => new RotateTransform(270),

				_ => null
			};

			return transform is null
				? source
				: new TransformedBitmap(source, transform);
		}

		/// <summary>
		/// Оптимизирует изображение и формирует вложение.
		/// </summary>
		private static Attachment Prepare(
			BitmapSource source,
			string name,
			bool png,
			int orientation,
			CancellationToken token
		)
		{
			token.ThrowIfCancellationRequested();

			var bitmap = Orient(
				Resize(source, MaxSide),
				orientation);

			foreach (var side in new[]
				{
					MaxSide,
					1536,
					1024
				})
			{
				token.ThrowIfCancellationRequested();

				var pixels = new WriteableBitmap(
					Resize(bitmap, side));

				BitmapEncoder encoder = png
					? new PngBitmapEncoder()
					: new JpegBitmapEncoder
					{
						QualityLevel = 88
					};

				encoder.Frames.Add(
					BitmapFrame.Create(pixels));

				using (var buffer = new MemoryStream())
				{
					encoder.Save(buffer);

					token.ThrowIfCancellationRequested();

					if (buffer.Length <= Attachment.MaxImageBytes)
					{
						return new Attachment
						{
							FileName = name,
							ImageId = Guid.NewGuid(),
							MediaType = png
								? "image/png"
								: "image/jpeg",
							SizeBytes = buffer.Length,
							PendingImage = buffer.ToArray()
						};
					}
				}
			}

			throw new InvalidDataException(
				"Не удалось уменьшить изображение до 5 МБ.");
		}
		#endregion
	}
}
