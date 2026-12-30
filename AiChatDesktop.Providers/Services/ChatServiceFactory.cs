using AiChatDesktop.Core.Enums;
using AiChatDesktop.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace AiChatDesktop.Providers.Services
{
	/// <summary>
	/// Фабрика API-сервисов.
	/// </summary>
	public sealed class ChatServiceFactory : IChatServiceFactory
	{
		#region Data
		#region Fields
		private readonly IServiceProvider _serviceProvider;
		#endregion
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует фабрику API-сервисов.
		/// </summary>
		/// <param name="serviceProvider">Поставщик зависимостей.</param>
		public ChatServiceFactory(IServiceProvider serviceProvider)
		{
			_serviceProvider = serviceProvider
				?? throw new ArgumentNullException(nameof(serviceProvider));
		}
		#endregion

		#region IChatServiceFactory members
		/// <inheritdoc />
		public IChatCompletionService GetService(ProviderType provider)
		{
			return _serviceProvider.GetRequiredKeyedService<IChatCompletionService>(provider);
		}
		#endregion
	}
}
