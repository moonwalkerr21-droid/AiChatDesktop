using AiChatDesktop.Application.Services;
using AiChatDesktop.Core.Enums;
using AiChatDesktop.Core.Interfaces;
using AiChatDesktop.Core.Interfaces.Updates;
using AiChatDesktop.Providers.Services;
using AiChatDesktop.Services;
using AiChatDesktop.Storage.Services;
using AiChatDesktop.Updates.Infrastructure;
using AiChatDesktop.Updates.Services;
using AiChatDesktop.ViewModels;
using AiChatDesktop.ViewModels.Dialogs;
using AiChatDesktop.Views;
using AiChatDesktop.Views.Dialogs;
using Microsoft.Extensions.DependencyInjection;

namespace AiChatDesktop.Infrastructure
{
	/// <summary>
	/// Расширения для регистрации зависимостей приложения.
	/// </summary>
	public static class ServiceCollectionExtensions
	{
		#region Public
		/// <summary>
		/// Регистрирует все сервисы, ViewModels и окна приложения.
		/// </summary>
		/// <param name="services">Коллекция сервисов приложения.</param>
		/// <returns>Коллекция с зарегистрированными зависимостями.</returns>
		public static IServiceCollection AddApplicationServices(
			this IServiceCollection services
		)
		{
			ArgumentNullException.ThrowIfNull(services);
			services.AddLogging();

			RegisterApplicationServices(services);

			RegisterHttpClients(services);

			RegisterViewModels(services);

			RegisterWindows(services);

			return services;
		}
		#endregion

		#region Private
		private static void RegisterApplicationServices(IServiceCollection services)
		{
			services.AddSingleton<ISettingsService, SettingsService>();
			services.AddSingleton<IChatStorageService, ChatStorageService>();
			services.AddSingleton<IFileDialogService, FileDialogService>();
			services.AddSingleton<IModelCapabilitiesService, ModelCapabilitiesService>();

			services.AddSingleton<IChatHistoryService, ChatHistoryService>();
			services.AddSingleton<IChatGenerationService, ChatGenerationService>();
			services.AddSingleton<IChatServiceFactory, ChatServiceFactory>();

			services.AddSingleton<ISettingsMigrationService, SettingsMigrationService>();

			services.AddTransient<IUpdateService, UpdateService>();

			services.AddSingleton<IUpdateArchiveValidator, UpdateArchiveValidator>();
			services.AddSingleton<IUpdateInstaller, UpdateInstaller>();
		}

		private static void RegisterHttpClients(IServiceCollection services)
		{
			services.AddHttpClient<AnthropicChatService>();

			services.AddHttpClient<OpenAiChatService>();

			services.AddKeyedTransient<IChatCompletionService>(
				ProviderType.Anthropic,
				(provider, _) => provider.GetRequiredService<AnthropicChatService>());

			services.AddKeyedTransient<IChatCompletionService>(
				ProviderType.OpenAiCompatible,
				(provider, _) => provider.GetRequiredService<OpenAiChatService>());

			services.AddHttpClient<IProxyCatalogService, ProxyCatalogService>();

			services.AddHttpClient<IGitHubUpdateService, GitHubUpdateService>(client =>
			{
				client.Timeout = TimeSpan.FromSeconds(10);
			});

			services.AddHttpClient<IUpdateDownloadService, UpdateDownloadService>(client =>
			{
				client.Timeout = TimeSpan.FromMinutes(10);
			});
		}

		private static void RegisterViewModels(IServiceCollection services)
		{
			services.AddSingleton<ChatWorkspace>();
			services.AddSingleton<AssistantStream>();
			services.AddSingleton<SidebarViewModel>();
			services.AddSingleton<ChatFeedViewModel>();
			services.AddSingleton<PromptInputViewModel>();
			services.AddSingleton<CodePanelViewModel>();
			services.AddSingleton<MainViewModel>();

			services.AddTransient<SettingsViewModel>();
			services.AddTransient<NewChatDialogViewModel>();
		}

		private static void RegisterWindows(IServiceCollection services)
		{
			services.AddTransient<NewChatDialog>();
			services.AddTransient<SettingsWindow>();

			services.AddSingleton<MainWindow>();
		}
		#endregion
	}
}
