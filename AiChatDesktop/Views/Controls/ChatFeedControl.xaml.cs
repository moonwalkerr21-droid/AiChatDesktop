using AiChatDesktop.Models;
using AiChatDesktop.ViewModels;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace AiChatDesktop.Views.Controls;

/// <summary>
/// Логика взаимодействия для ChatFeedControl.xaml
/// </summary>
public partial class ChatFeedControl : UserControl
{
    private ChatFeedViewModel? _viewModel;

    /// <summary>
    /// Инициализирует экземпляр типа <see cref="ChatFeedControl"/>.
    /// </summary>
    public ChatFeedControl()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    /// <summary>
    /// Перепривязывает подписки к новой ViewModel.
    /// </summary>
    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_viewModel is not null)
            _viewModel.Messages.CollectionChanged -= OnMessagesChanged;

        _viewModel = DataContext as ChatFeedViewModel;
        if (_viewModel is not null)
            _viewModel.Messages.CollectionChanged += OnMessagesChanged;
    }

    /// <summary>
    /// Подписывается на новые сообщения для отслеживания стриминга и скроллит вниз.
    /// </summary>
    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
        {
            foreach (Message oldMessage in e.OldItems)
            {
                oldMessage.PropertyChanged -= OnMessagePropertyChanged;
            }
        }

        if (e.NewItems is not null)
        {
            foreach (Message newMessage in e.NewItems)
            {
                newMessage.PropertyChanged += OnMessagePropertyChanged;
            }
        }

        MessageScroll.ScrollToEnd();
    }

    /// <summary>
    /// Скроллит вниз при обновлении текста сообщения.
    /// </summary>
    private void OnMessagePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Message.Text))
        {
            MessageScroll.ScrollToEnd();
        }
    }
}
