using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using AiChatDesktop.Application.Context;
using AiChatDesktop.Core.Enums;
using AiChatDesktop.Core.Models;
using AiChatDesktop.ViewModels;
using AiChatDesktop.Views.Dialogs;
using ICSharpCode.AvalonEdit;

namespace AiChatDesktop.Views.Controls
{
	/// <summary>
	/// Индикатор бюджета и вызов окна контекста.
	/// </summary>
	public sealed class ContextButton : Button
	{
		#region Data
		#region Fields
		private readonly DispatcherTimer _timer = new()
		{
			Interval = TimeSpan.FromMilliseconds(400)
		};

		private PromptInputViewModel? _viewModel;

		private TextEditor? _editor;

		private INotifyCollectionChanged? _files;

		private CancellationTokenSource? _work;
		#endregion
		#endregion

		#region .ctor
		/// <summary>
		/// Подключает отложенный подсчёт после загрузки редактора.
		/// </summary>
		public ContextButton()
		{
			Loaded += (_, _) => Connect();
			Unloaded += (_, _) => Disconnect();
			DataContextChanged += (_, _) => Connect();
			_timer.Tick += UpdateEstimate;
		}
		#endregion

		#region Overrided
		/// <inheritdoc />
		protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
		{
			base.OnPropertyChanged(e);

			if (e.Property == TagProperty && IsLoaded)
			{
				Connect();
			}
		}

		/// <inheritdoc />
		protected override void OnClick()
		{
			if (_viewModel?.CurrentChat is not { } chat || _editor == null || _viewModel.IsGenerating)
			{
				return;
			}
			try
			{
				var draft = new Message
				{
					ChatId = chat.Id,
					Role = MessageRole.User,
					Text = _editor.Text,
					Attachments = _viewModel.Attachments.ToList()
				};

				new ContextWindow(_viewModel, chat, draft)
				{
					Owner = Window.GetWindow(this)
				}.ShowDialog();
				Schedule();
			}
			catch (Exception ex)
			{
				MessageBox.Show(ex.Message, "Контекст");
			}
		}
		#endregion

		#region Private
		private void Disconnect()
		{
			_timer.Stop();
			_work?.Cancel();
			if (_viewModel != null)
			{
				_viewModel.PropertyChanged -= Changed;
			}
			if (_editor != null)
			{
				_editor.TextChanged -= Schedule;
			}
			if (_files != null)
			{
				_files.CollectionChanged -= Schedule;
			}
			_viewModel = null;
			_editor = null;
			_files = null;
		}

		private void Connect()
		{
			Disconnect();
			if (!IsLoaded || DataContext is not PromptInputViewModel viewModel || Tag is not TextEditor editor)
			{
				return;
			}

			_viewModel = viewModel;
			_editor = editor;
			_files = viewModel.Attachments;
			viewModel.PropertyChanged += Changed;
			editor.TextChanged += Schedule;
			_files.CollectionChanged += Schedule;
			Content = "Контекст";
			Schedule();
		}

		private void Changed(
			object? sender,
			PropertyChangedEventArgs e
		)
		{
			if (e.PropertyName == nameof(PromptInputViewModel.Attachments))
			{
				Connect();
			}
			else if (e.PropertyName is nameof(PromptInputViewModel.IsGenerating)
				or nameof(PromptInputViewModel.ProfileName)
				or nameof(PromptInputViewModel.CurrentModelDisplay))
			{
				Schedule();
			}
		}

		private void Schedule(
			object? sender = null,
			EventArgs? e = null
		)
		{
			_work?.Cancel();
			_timer.Stop();
			IsEnabled = _viewModel?.CurrentChat != null && !_viewModel.IsGenerating;
			if (IsEnabled)
			{
				_timer.Start();
			}
		}

		private async void UpdateEstimate(
			object? sender,
			EventArgs e
		)
		{
			await UpdateEstimateAsync();
		}

		private async Task UpdateEstimateAsync()
		{
			_timer.Stop();
			if (_viewModel?.CurrentChat is not { } chat || _editor == null || _viewModel.IsGenerating)
			{
				return;
			}

			using (var cancellationTokenSource = new CancellationTokenSource())
			{
				_work = cancellationTokenSource;
				try
				{
					var snapshot = _editor.Document.CreateSnapshot();
					var history = chat.Messages.ToArray();
					var options = chat.Context;
					var system = _viewModel.SystemPrompt;
					var files = _viewModel.Attachments.ToList();
					var plan = await Task.Run(
						() =>
						{
							var draft = new Message
							{
								ChatId = chat.Id,
								Role = MessageRole.User,
								Text = snapshot.Text,
								Attachments = files
							};
							return ContextPlanner.Build(history, draft, system, options, cancellationTokenSource.Token);
						},
						cancellationTokenSource.Token);

					if (cancellationTokenSource.IsCancellationRequested)
					{
						return;
					}
					Content = $"Контекст ≈ {100.0 * plan.Tokens / plan.Limit:0}%";
					SetResourceReference(
						ForegroundProperty,
						plan.Error != null ? "ErrorBrush"
						: plan.Tokens >= plan.Limit * 0.85 ? "AccentBrush" : "VioletBrush");
					ToolTip = $"{_viewModel?.ProfileName} · {options.Mode} · ≈ {plan.Tokens:N0} / {plan.Limit:N0} токенов\n"
						+ ContextWindow.Usage(chat) + "\nНажмите для настройки";
				}
				catch (OperationCanceledException) when (cancellationTokenSource.IsCancellationRequested)
				{
					return;
				}
				catch (Exception ex)
				{
					Content = "Контекст";
					ToolTip = ex.Message;
				}
				finally
				{
					if (_work == cancellationTokenSource)
					{
						_work = null;
					}
				}
			}
		}
		#endregion
	}
}
