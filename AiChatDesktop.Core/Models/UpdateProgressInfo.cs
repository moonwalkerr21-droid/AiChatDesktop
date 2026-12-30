namespace AiChatDesktop.Core.Models
{
	/// <summary>
	/// Содержит информацию о текущем состоянии установки обновления.
	/// </summary>
	public sealed class UpdateProgressInfo
	{
		#region Properties
		/// <summary>
		/// Текст текущей операции.
		/// </summary>
		public string Status
		{
			get;
		}

		/// <summary>
		/// Прогресс выполнения операции от 0 до 1.
		/// </summary>
		public double Progress
		{
			get;
		}
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует экземпляр типа <see cref="UpdateProgressInfo" />.
		/// </summary>
		/// <param name="status">Текущий этап обновления.</param>
		/// <param name="progress">Показатель выполнения операции.</param>
		public UpdateProgressInfo(
			string status,
			double progress
		)
		{
			Status = status;
			Progress = Math.Clamp(progress, 0, 1);
		}
		#endregion
	}
}
