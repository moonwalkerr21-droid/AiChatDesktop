using AiChatDesktop.Providers.Anthropic;
using AiChatDesktop.Providers.OpenAiCompatible;
using AiChatDesktop.Services;
using AiChatDesktop.Services.Interfaces;
using AiChatDesktop.ViewModels;
using AiChatDesktop.Views;
using Microsoft.Extensions.DependencyInjection;

namespace AiChatDesktop.Infrastructure;

/// <summary>
/// Расширения для регистрации в DI-контейнере.
/// </summary>
public static class ServiceCollectionExtensions
{
	/// <summary>
	/// Регистрирует все сервисы, ViewModels и окна приложения.
	/// </summary>
	public static IServiceCollection AddApplicationServices(this IServiceCollection services)
	{
		services.AddSingleton<ISettingsService, SettingsService>();
		services.AddSingleton<IChatStorageService, ChatStorageService>();
		services.AddSingleton<IFileDialogService, FileDialogService>();
		services.AddSingleton<IModelCapabilitiesService, ModelCapabilitiesService>();

		services.AddHttpClient<AnthropicChatService>();
		services.AddHttpClient<OpenAiChatService>();
		services.AddHttpClient<IProxyCatalogService, ProxyCatalogService>();
		services.AddSingleton<ChatServiceFactory>();

		services.AddSingleton<SidebarViewModel>();
		services.AddSingleton<ChatFeedViewModel>();
		services.AddSingleton<PromptInputViewModel>();
		services.AddSingleton<CodePanelViewModel>();
		services.AddSingleton<MainViewModel>();

		services.AddTransient<SettingsViewModel>();
		services.AddTransient<NewChatDialogViewModel>();
		services.AddTransient<NewChatDialog>();
		services.AddTransient<SettingsWindow>();

		services.AddSingleton<MainWindow>();

		return services;
	}
}