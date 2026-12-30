using AiChatDesktop.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AiChatDesktop.ViewModels
{
	/// <summary>
	/// Последовательно выполняет операции записи вне диспетчера WPF.
	/// </summary>
	public sealed partial class ChatWorkspace : ObservableObject
	{
		#region Data
		#region Fields
		private readonly SemaphoreSlim _queue = new(1, 1);

		private int _pending;

		[ObservableProperty]
		private bool _isReady = true;
		#endregion
		#endregion

		#region Properties
		/// <summary>
		/// Чат, в который в данный момент поступает ответ.
		/// </summary>
		public Chat? GeneratingChat
		{
			get;
			set;
		}
		#endregion

		#region Public
		/// <summary>
		/// Возвращает сообщение об ошибке или null при успехе.
		/// </summary>
		/// <param name="operation">Операция записи.</param>
		public async Task<string?> WriteAsync(Func<string?> operation)
		{
			_pending++;
			IsReady = false;
			await _queue.WaitAsync();

			try
			{
				return await Task.Run(operation);
			}
			catch (Exception ex)
			{
				return ex.Message;
			}
			finally
			{
				_queue.Release();
				IsReady = --_pending == 0;
			}
		}
		#endregion
	}
}
