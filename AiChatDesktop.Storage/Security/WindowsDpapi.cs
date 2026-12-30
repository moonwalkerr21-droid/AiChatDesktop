using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace AiChatDesktop.Storage.Security
{
	/// <summary>
	/// Минимальная обёртка Windows DPAPI без дополнительной NuGet-зависимости.
	/// </summary>
	public static class WindowsDpapi
	{
		#region Data
		#region Consts
		private const uint CryptProtectUiForbidden = 0x1;

		private const string Prefix = "dpapi:v1:";
		#endregion
		#endregion

		#region Public
		/// <summary>
		/// Защищает строку для текущей учётной записи Windows.
		/// </summary>
		/// <param name="value">Исходное значение.</param>
		/// <returns>Результат преобразования.</returns>
		public static string ProtectString(string value)
		{
			ArgumentNullException.ThrowIfNull(value);
			var plaintext = Encoding.UTF8.GetBytes(value);

			try
			{
				return Prefix + Convert.ToBase64String(Transform(plaintext, protect: true));
			}
			finally
			{
				CryptographicOperations.ZeroMemory(plaintext);
			}
		}

		/// <summary>
		/// Восстанавливает строку, защищённую для текущей учётной записи Windows.
		/// </summary>
		/// <param name="protectedValue">Защищённое значение.</param>
		/// <returns>Результат преобразования.</returns>
		public static string UnprotectString(string protectedValue)
		{
			ArgumentException.ThrowIfNullOrWhiteSpace(protectedValue);

			if (!protectedValue.StartsWith(Prefix, StringComparison.Ordinal))
			{
				throw new CryptographicException("Данные не имеют ожидаемого формата DPAPI v1.");
			}

			byte[] ciphertext;
			try
			{
				ciphertext = Convert.FromBase64String(protectedValue[Prefix.Length..]);
			}
			catch (FormatException ex)
			{
				throw new CryptographicException("Повреждён зашифрованный блок DPAPI.", ex);
			}

			var plaintext = Transform(ciphertext, protect: false);
			try
			{
				return Encoding.UTF8.GetString(plaintext);
			}
			finally
			{
				CryptographicOperations.ZeroMemory(ciphertext);
				CryptographicOperations.ZeroMemory(plaintext);
			}
		}
		#endregion

		#region Private
		[DllImport("crypt32.dll", ExactSpelling = true, SetLastError = true, CharSet = CharSet.Unicode)]
		[return: MarshalAs(UnmanagedType.Bool)]
		private static extern bool CryptProtectData(
			ref DataBlob dataIn,
			string? description,
			IntPtr optionalEntropy,
			IntPtr reserved,
			IntPtr promptStruct,
			uint flags,
			out DataBlob dataOut
		);

		[DllImport("crypt32.dll", ExactSpelling = true, SetLastError = true, CharSet = CharSet.Unicode)]
		[return: MarshalAs(UnmanagedType.Bool)]
		private static extern bool CryptUnprotectData(
			ref DataBlob dataIn,
			out IntPtr description,
			IntPtr optionalEntropy,
			IntPtr reserved,
			IntPtr promptStruct,
			uint flags,
			out DataBlob dataOut
		);

		[DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
		private static extern IntPtr LocalFree(IntPtr memory);

		private static byte[] Transform(
			byte[] input,
			bool protect
		)
		{
			if (!OperatingSystem.IsWindows())
			{
				throw new PlatformNotSupportedException("Windows DPAPI доступен только в Windows.");
			}

			ArgumentNullException.ThrowIfNull(input);

			IntPtr inputMemory = IntPtr.Zero;
			IntPtr outputMemory = IntPtr.Zero;
			IntPtr descriptionMemory = IntPtr.Zero;
			var outputLength = 0;

			try
			{
				inputMemory = Marshal.AllocHGlobal(Math.Max(input.Length, 1));
				if (input.Length > 0)
				{
					Marshal.Copy(input, 0, inputMemory, input.Length);
				}

				var inputBlob = new DataBlob
				{
					Length = input.Length,
					Data = inputMemory
				};

				DataBlob outputBlob;
				bool succeeded;

				if (protect)
				{
					succeeded = CryptProtectData(
						ref inputBlob,
						"AiChatDesktop protected data",
						IntPtr.Zero,
						IntPtr.Zero,
						IntPtr.Zero,
						CryptProtectUiForbidden,
						out outputBlob);
				}
				else
				{
					succeeded = CryptUnprotectData(
						ref inputBlob,
						out descriptionMemory,
						IntPtr.Zero,
						IntPtr.Zero,
						IntPtr.Zero,
						CryptProtectUiForbidden,
						out outputBlob);
				}

				if (!succeeded)
				{
					throw new Win32Exception(
						Marshal.GetLastWin32Error(),
						protect
						? "Не удалось зашифровать данные через Windows DPAPI."
						: "Не удалось расшифровать данные через Windows DPAPI. Проверьте учётную запись Windows.");
				}

				outputMemory = outputBlob.Data;
				outputLength = outputBlob.Length;
				return CopyResult(outputBlob);
			}
			finally
			{
				ReleaseBuffers(outputMemory, outputLength, descriptionMemory, inputMemory, input.Length);
			}
		}

		private static byte[] CopyResult(DataBlob outputBlob)
		{
			if (outputBlob.Length < 0 || outputBlob.Length > 64 * 1024 * 1024)
			{
				throw new CryptographicException("DPAPI вернул недопустимый размер данных.");
			}

			if (outputBlob.Length > 0 && outputBlob.Data == IntPtr.Zero)
			{
				throw new CryptographicException("DPAPI вернул пустой указатель результата.");
			}

			var result = new byte[outputBlob.Length];
			if (outputBlob.Length > 0)
			{
				Marshal.Copy(outputBlob.Data, result, 0, outputBlob.Length);
			}

			return result;
		}

		private static void ReleaseBuffers(
			IntPtr outputMemory,
			int outputLength,
			IntPtr descriptionMemory,
			IntPtr inputMemory,
			int inputLength
		)
		{
			if (outputMemory != IntPtr.Zero)
			{
				if (outputLength > 0 && outputLength <= 64 * 1024 * 1024)
				{
					var zeros = new byte[outputLength];
					Marshal.Copy(zeros, 0, outputMemory, outputLength);
				}

				LocalFree(outputMemory);
			}

			if (descriptionMemory != IntPtr.Zero)
			{
				LocalFree(descriptionMemory);
			}

			if (inputMemory != IntPtr.Zero)
			{
				if (inputLength > 0)
				{
					var zeros = new byte[inputLength];
					Marshal.Copy(zeros, 0, inputMemory, inputLength);
				}

				Marshal.FreeHGlobal(inputMemory);
			}
		}
		#endregion
	}
}
