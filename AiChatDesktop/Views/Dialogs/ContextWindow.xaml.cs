using System.Windows;
using AiChatDesktop.Application.Context;
using AiChatDesktop.Core.Enums;
using AiChatDesktop.Core.Models;
using AiChatDesktop.ViewModels;

namespace AiChatDesktop.Views.Dialogs
{
	/// <summary>
	/// Показывает состав запроса и настройки текущего чата.
	/// </summary>
	public partial class ContextWindow : Window
	{
		#region Data
		#region Fields
		private readonly PromptInputViewModel _viewModel;

		private readonly Chat _chat;

		private readonly Message _draft;

		private readonly Message[] _history;

		private readonly string _system;

		private readonly Dictionary<Guid, int> _numbers = new();

		private readonly Dictionary<string, Guid> _labels = new();

		private readonly Guid? _boundary;

		private Guid? _through;

		private ContextOptions? _pending;

		private CancellationTokenSource? _work;

		private bool _updating;
		#endregion
		#endregion

		#region .ctor
		/// <summary>
		/// Создаёт независимый предпросмотр запроса с текущим черновиком.
		/// </summary>
		/// <param name="vm">Модель редактора запроса.</param>
		/// <param name="chat">Чат для выполнения операции.</param>
		/// <param name="draft">Черновик текущего сообщения.</param>
		public ContextWindow(
			PromptInputViewModel vm,
			Chat chat,
			Message draft
		)
		{
			InitializeComponent();
			_viewModel = vm ?? throw new ArgumentNullException(nameof(vm));
			_chat = chat ?? throw new ArgumentNullException(nameof(chat));
			_draft = draft ?? throw new ArgumentNullException(nameof(draft));
			_system = vm.SystemPrompt;
			_history = chat.Messages.ToArray();
			_boundary = _history
				.Reverse()
				.Where(message => message.Role == MessageRole.User)
				.Skip(2)
				.FirstOrDefault()?.Id;

			var options = chat.Context;
			_through = options.CompactThrough;
			Last.Text = vm.ProfileName + " · " + Usage(chat);
			Mode.ItemsSource = new[]
			{
				ContextOptions.Economy,
				ContextOptions.Balanced,
				ContextOptions.Extended,
				ContextOptions.Full,
				ContextOptions.Custom
			};
			Mode.SelectedItem = options.Mode;
			if (Mode.SelectedIndex < 0)
			{
				Mode.SelectedIndex = 1;
			}
			Quotes.ItemsSource = new[]
			{
				"Выключены",
				"Включены"
			};
			Configure();

			LoadPins(options);

			Mode.SelectionChanged += OnModeChanged;
			Budget.TextChanged += OnPreviewChanged;
			Turns.TextChanged += OnPreviewChanged;
			Quotes.SelectionChanged += OnPreviewChanged;
			Pins.SelectionChanged += OnPreviewChanged;
			Closed += (_, _) => _work?.Cancel();
			Loaded += OnPreviewChanged;
		}
		#endregion

		#region Public
		/// <summary>
		/// Отображает статистику последнего ответа без подстановки нулей.
		/// </summary>
		internal static string Usage(Chat chat)
		{
			static string Number(long? value) => value?.ToString("N0") ?? "—";
			return chat.LastInputTokens == null && chat.LastOutputTokens == null
				? "Статистика API пока недоступна"
				: $"Последний запрос · вход {Number(chat.LastInputTokens)} · выход {Number(chat.LastOutputTokens)}";
		}
		#endregion

		#region Private
		private void LoadPins(ContextOptions options)
		{
			var group = new List<string>();
			Guid key = default;
			for (var i = 0; i < _history.Length; i++)
			{
				var message = _history[i];
				if (i == 0 || message.Role == MessageRole.User)
				{
					if (group.Count > 0)
					{
						_labels[string.Join("\n", group)] = key;
					}
					group.Clear();
					key = message.Id;
				}

				_numbers[message.Id] = i + 1;
				group.Add(Label(message));
			}

			if (group.Count > 0)
			{
				_labels[string.Join("\n", group)] = key;
			}
			Pins.ItemsSource = _labels.Keys.ToArray();
			var pinned = options.Pins.ToHashSet();
			foreach (var pair in _labels)
			{
				if (pinned.Contains(pair.Value))
				{
					Pins.SelectedItems.Add(pair.Key);
				}
			}
		}

		private string Label(Message message)
		{
			if (message.Id == Guid.Empty)
			{
				return message.Text;
			}
			var name = message.Id == _draft.Id ? "Черновик"
				: $"#{_numbers[message.Id]} · {(message.Role == MessageRole.User ? "Вы" : "ИИ")}";
			var files = string.Join(", ", message.Attachments.Select(a => a.FileName));
			return name + (files.Length > 0 ? " · " + files : "") + "\n" + TextInfoCache.Excerpt(message.Text);
		}

		private void Configure()
		{
			_updating = true;
			var mode = (string)Mode.SelectedItem;
			var custom = mode == ContextOptions.Custom;
			Budget.IsEnabled = custom || mode == ContextOptions.Full;
			Turns.IsEnabled = Quotes.IsEnabled = custom;
			Budget.Text = (Budget.IsEnabled ? _chat.Context.Budget : new ContextOptions
				{
					Mode = mode
				}.Limit).ToString();
			Turns.Text = custom ? _chat.Context.Turns.ToString() : mode == ContextOptions.Economy ? "4" : "Все по бюджету";
			Quotes.SelectedIndex = (custom ? _chat.Context.Summarize
				: mode is ContextOptions.Balanced or ContextOptions.Extended) ? 1 : 0;
			_updating = false;
		}

		private async void OnModeChanged(
			object sender,
			RoutedEventArgs e
		)
		{
			Configure();
			await RefreshAsync();
		}

		private async void OnPreviewChanged(
			object sender,
			RoutedEventArgs e
		)
		{
			await RefreshAsync();
		}

		private async Task RefreshAsync()
		{
			if (_updating)
			{
				return;
			}
			_work?.Cancel();
			ApplyButton.IsEnabled = false;
			_pending = null;
			Preview.ItemsSource = null;
			Stats.Text = "";
			Warning.Text = "";
			var mode = (string)Mode.SelectedItem;
			CompressButton.IsEnabled = _boundary != null && mode != ContextOptions.Full;
			ResetButton.IsEnabled = _through != null && mode != ContextOptions.Full;
			var turns = _chat.Context.Turns;
			if (!int.TryParse(Budget.Text, out var budget) || budget is < 1024 or > 2000000
				|| Turns.IsEnabled && (!int.TryParse(Turns.Text, out turns) || turns is < 0 or > 10000))
			{
				Warning.Text = "Бюджет от 1 024 до 2 000 000, число пар от 0 до 10 000.";
				return;
			}

			var options = new ContextOptions
			{
				Mode = mode,
				Budget = Budget.IsEnabled ? budget : _chat.Context.Budget,
				Turns = turns,
				Summarize = Quotes.IsEnabled ? Quotes.SelectedIndex == 1 : _chat.Context.Summarize,
				Pins = Pins.SelectedItems.Cast<string>().Select(label => _labels[label]).ToList(),
				CompactThrough = mode == ContextOptions.Full ? null : _through
			};

			using (var cancellationTokenSource = new CancellationTokenSource())
			{
				_work = cancellationTokenSource;
				try
				{
					var plan = await Task.Run(
						() => ContextPlanner.Build(_history, _draft, _system, options, cancellationTokenSource.Token),
						cancellationTokenSource.Token);
					if (cancellationTokenSource.IsCancellationRequested)
					{
						return;
					}
					var rows = plan.Messages.Select(Label).ToList();
					if (!string.IsNullOrWhiteSpace(_system))
					{
						rows.Insert(0, "Система\n" + TextInfoCache.Excerpt(_system));
					}
					Preview.ItemsSource = rows;
					Stats.Text = $"≈ {plan.Tokens:N0} / {plan.Limit:N0} токенов · вне запроса {plan.Omitted} сообщ."
						+ (options.CompactThrough != null ? " · ручное сжатие" : "");
					if (plan.Summary.Length > 0)
					{
						Stats.Text += " · добавлены цитаты";
					}
					Warning.Text = plan.Error ?? "";
					_pending = options;
					ApplyButton.IsEnabled = true;
				}
				catch (OperationCanceledException) when (cancellationTokenSource.IsCancellationRequested)
				{
					return;
				}
				catch (Exception ex)
				{
					Warning.Text = ex.Message;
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

		private async void Compress(
			object sender,
			RoutedEventArgs e
		)
		{
			_through = _boundary;
			await RefreshAsync();
		}

		private async void Reset(
			object sender,
			RoutedEventArgs e
		)
		{
			_through = null;
			await RefreshAsync();
		}

		private async void Apply(
			object sender,
			RoutedEventArgs e
		)
		{
			await ApplyContextAsync();
		}

		private async Task ApplyContextAsync()
		{
			if (_pending == null)
			{
				return;
			}
			try
			{
				IsEnabled = false;
				await _viewModel.SaveContextAsync(_chat, _pending);
				if (!IsLoaded)
				{
					return;
				}
				DialogResult = true;
			}
			catch (Exception ex)
			{
				Warning.Text = ex.Message;
			}
			finally
			{
				IsEnabled = true;
			}
		}
		#endregion
	}
}
