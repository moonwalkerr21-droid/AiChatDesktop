namespace AiChatDesktop.Core.Interfaces.Updates
{
	/// <summary>
	/// Предоставляет операции миграции пользовательских настроек.
	/// </summary>
	public interface ISettingsMigrationService
	{
		/// <summary>
		/// Применяет ожидающую миграцию настроек после обновления приложения.
		/// </summary>
		void ApplyPendingSettingsMerge();
	}
}
