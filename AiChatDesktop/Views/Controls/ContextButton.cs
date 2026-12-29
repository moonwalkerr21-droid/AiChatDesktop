using AiChatDesktop.Models;
using AiChatDesktop.Services.Context;
using AiChatDesktop.ViewModels;
using AiChatDesktop.Views.Dialogs;
using ICSharpCode.AvalonEdit;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace AiChatDesktop.Views.Controls;

public sealed class ContextButton : Button
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(400) };
    private PromptInputViewModel? _vm;
    private TextEditor? _editor;
    private INotifyCollectionChanged? _files;
    private CancellationTokenSource? _work;

    public ContextButton()
    {
        Loaded += (_, _) => Connect();
        Unloaded += (_, _) => Disconnect();
        DataContextChanged += (_, _) => Connect();
        _timer.Tick += UpdateEstimate;
    }

    private void Disconnect()
    {
        _timer.Stop();
        _work?.Cancel();
        if (_vm != null) _vm.PropertyChanged -= Changed;
        if (_editor != null) _editor.TextChanged -= Schedule;
        if (_files != null) _files.CollectionChanged -= Schedule;
        _vm = null;
        _editor = null;
        _files = null;
    }

    private void Connect()
    {
        Disconnect();
        if (!IsLoaded || DataContext is not PromptInputViewModel vm || Tag is not TextEditor editor)
        {
            return;
        }

        _vm = vm;
        _editor = editor;
        _files = vm.Attachments;
        vm.PropertyChanged += Changed;
        editor.TextChanged += Schedule;
        _files.CollectionChanged += Schedule;
        Content = "Контекст";
        Schedule();
    }

    private void Changed(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PromptInputViewModel.Attachments))
        {
            Connect();
        }
        else if (e.PropertyName is nameof(PromptInputViewModel.IsGenerating)
            or nameof(PromptInputViewModel.CurrentModelDisplay))
        {
            Schedule();
        }
    }

    private void Schedule(object? sender = null, EventArgs? e = null)
    {
        _work?.Cancel();
        _timer.Stop();
        IsEnabled = _vm?.CurrentChat != null && !_vm.IsGenerating;
        if (IsEnabled) _timer.Start();
    }

    private async void UpdateEstimate(object? sender, EventArgs e)
    {
        _timer.Stop();
        if (_vm?.CurrentChat is not { } chat || _editor == null || _vm.IsGenerating)
        {
            return;
        }

        using var cts = new CancellationTokenSource();
        _work = cts;
        try
        {
            var snapshot = _editor.Document.CreateSnapshot();
            var history = chat.Messages.ToArray();
            var options = chat.Context;
            var system = _vm.SystemPrompt;
            var files = _vm.Attachments.ToList();
            var plan = await Task.Run(() =>
            {
                var draft = new Message
                {
                    ChatId = chat.Id, Role = MessageRole.User, Text = snapshot.Text, Attachments = files
                };
                return ContextPlanner.Build(history, draft, system, options, cts.Token);
            }, cts.Token);

            if (cts.IsCancellationRequested) return;
            Content = $"Контекст ≈ {100.0 * plan.Tokens / plan.Limit:0}%";
            SetResourceReference(ForegroundProperty, plan.Error != null ? "ErrorBrush"
                : plan.Tokens >= plan.Limit * 0.85 ? "AccentBrush" : "NeonCyanBrush");
            ToolTip = $"{options.Mode} · ≈ {plan.Tokens:N0} / {plan.Limit:N0} токенов\n"
                + ContextWindow.Usage(chat) + "\nНажмите для настройки";
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            Content = "Контекст";
            ToolTip = ex.Message;
        }
        finally
        {
            if (_work == cts) _work = null;
        }
    }

    protected override void OnClick()
    {
        if (_vm?.CurrentChat is not { } chat || _editor == null || _vm.IsGenerating) return;
        try
        {
            var draft = new Message
            {
                ChatId = chat.Id, Role = MessageRole.User, Text = _editor.Text,
                Attachments = _vm.Attachments.ToList()
            };

            new ContextWindow(_vm, chat, draft) { Owner = Window.GetWindow(this) }.ShowDialog();
            Schedule();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Контекст");
        }
    }
}
