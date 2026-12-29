using AiChatDesktop.Models;
using AiChatDesktop.Services.Context;
using AiChatDesktop.ViewModels;
using System.Windows;

namespace AiChatDesktop.Views.Dialogs;

public partial class ContextWindow : Window
{
    private readonly PromptInputViewModel _vm;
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

    public ContextWindow(PromptInputViewModel vm, Chat chat, Message draft)
    {
        InitializeComponent();
        _vm = vm;
        _chat = chat;
        _draft = draft;
        _system = vm.SystemPrompt;
        _history = chat.Messages.ToArray();
        _boundary = _history.Reverse().Where(m => m.Role == MessageRole.User).Skip(2).FirstOrDefault()?.Id;

        var options = chat.Context;
        _through = options.CompactThrough;
        Last.Text = Usage(chat);
        Mode.ItemsSource = new[] { ContextOptions.Economy, ContextOptions.Balanced,
            ContextOptions.Extended, ContextOptions.Full, ContextOptions.Custom };
        Mode.SelectedItem = options.Mode;
        if (Mode.SelectedIndex < 0) Mode.SelectedIndex = 1;
        Quotes.ItemsSource = new[] { "Выключены", "Включены" };
        Configure();

        var group = new List<string>();
        Guid key = default;
        for (var i = 0; i < _history.Length; i++)
        {
            var m = _history[i];
            if (i == 0 || m.Role == MessageRole.User)
            {
                if (group.Count > 0) _labels[string.Join("\n", group)] = key;
                group.Clear();
                key = m.Id;
            }

            _numbers[m.Id] = i + 1;
            group.Add(Label(m));
        }

        if (group.Count > 0) _labels[string.Join("\n", group)] = key;
        Pins.ItemsSource = _labels.Keys.ToArray();
        var pinned = options.Pins.ToHashSet();
        foreach (var pair in _labels)
        {
            if (pinned.Contains(pair.Value)) Pins.SelectedItems.Add(pair.Key);
        }

        Mode.SelectionChanged += (_, _) => { Configure(); Refresh(); };
        Budget.TextChanged += (_, _) => Refresh();
        Turns.TextChanged += (_, _) => Refresh();
        Quotes.SelectionChanged += (_, _) => Refresh();
        Pins.SelectionChanged += (_, _) => Refresh();
        Closed += (_, _) => _work?.Cancel();
        Refresh();
    }

    internal static string Usage(Chat chat)
    {
        static string Number(long? value) => value?.ToString("N0") ?? "—";
        return chat.LastInputTokens == null && chat.LastOutputTokens == null
            ? "Статистика API пока недоступна"
            : $"Последний запрос · вход {Number(chat.LastInputTokens)} · выход {Number(chat.LastOutputTokens)}";
    }

    private string Label(Message m)
    {
        if (m.Id == Guid.Empty) return m.Text;
        var name = m.Id == _draft.Id ? "Черновик"
            : $"#{_numbers[m.Id]} · {(m.Role == MessageRole.User ? "Вы" : "ИИ")}";
        var files = string.Join(", ", m.Attachments.Select(a => a.FileName));
        return name + (files.Length > 0 ? " · " + files : "") + "\n" + TextInfoCache.Excerpt(m.Text);
    }

    private void Configure()
    {
        _updating = true;
        var mode = (string)Mode.SelectedItem;
        var custom = mode == ContextOptions.Custom;
        Budget.IsEnabled = custom || mode == ContextOptions.Full;
        Turns.IsEnabled = Quotes.IsEnabled = custom;
        Budget.Text = (Budget.IsEnabled ? _chat.Context.Budget : new ContextOptions { Mode = mode }.Limit).ToString();
        Turns.Text = custom ? _chat.Context.Turns.ToString() : mode == ContextOptions.Economy ? "4" : "Все по бюджету";
        Quotes.SelectedIndex = (custom ? _chat.Context.Summarize
            : mode is ContextOptions.Balanced or ContextOptions.Extended) ? 1 : 0;
        _updating = false;
    }

    private async void Refresh()
    {
        if (_updating) return;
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
            Mode = mode, Budget = Budget.IsEnabled ? budget : _chat.Context.Budget,
            Turns = turns, Summarize = Quotes.IsEnabled ? Quotes.SelectedIndex == 1 : _chat.Context.Summarize,
            Pins = Pins.SelectedItems.Cast<string>().Select(label => _labels[label]).ToList(),
            CompactThrough = mode == ContextOptions.Full ? null : _through
        };

        using var cts = new CancellationTokenSource();
        _work = cts;
        try
        {
            var plan = await Task.Run(() => ContextPlanner.Build(_history, _draft, _system, options, cts.Token), cts.Token);
            if (cts.IsCancellationRequested) return;
            var rows = plan.Messages.Select(Label).ToList();
            if (!string.IsNullOrWhiteSpace(_system)) rows.Insert(0, "Система\n" + TextInfoCache.Excerpt(_system));
            Preview.ItemsSource = rows;
            Stats.Text = $"≈ {plan.Tokens:N0} / {plan.Limit:N0} токенов · вне запроса {plan.Omitted} сообщ."
                + (options.CompactThrough != null ? " · ручное сжатие" : "");
            if (plan.Summary.Length > 0) Stats.Text += " · добавлены цитаты";
            Warning.Text = plan.Error ?? "";
            _pending = options;
            ApplyButton.IsEnabled = true;
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { Warning.Text = ex.Message; }
        finally
        {
            if (_work == cts) _work = null;
        }
    }

    private void Compress(object sender, RoutedEventArgs e)
    {
        _through = _boundary;
        Refresh();
    }

    private void Reset(object sender, RoutedEventArgs e)
    {
        _through = null;
        Refresh();
    }

    private void Apply(object sender, RoutedEventArgs e)
    {
        if (_pending == null) return;
        try
        {
            _vm.SaveContext(_chat, _pending);
            DialogResult = true;
        }
        catch (Exception ex) { Warning.Text = ex.Message; }
    }
}
