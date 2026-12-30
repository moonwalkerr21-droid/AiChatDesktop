namespace AiChatDesktop.Core.Interfaces
{
	/// <summary>
	/// Сервис диалогов открытия и сохранения файлов.
	/// </summary>
	public interface IFileDialogService
	{
		/// <summary>
		/// Открывает диалог выбора файла и возвращает путь или null при отмене.
		/// </summary>
		/// <param name="filter">Фильтр расширений файлов.</param>
		/// <param name="title">Заголовок окна.</param>
		string? OpenFile(
			string filter,
			string title
		);

		/// <summary>
		/// Открывает диалог сохранения файла и возвращает путь или null при отмене.
		/// </summary>
		/// <param name="filter">Фильтр расширений файлов.</param>
		/// <param name="title">Заголовок окна.</param>
		/// <param name="defaultFileName">Предлагаемое имя файла.</param>
		string? SaveFile(
			string filter,
			string title,
			string defaultFileName
		);
	}
}
