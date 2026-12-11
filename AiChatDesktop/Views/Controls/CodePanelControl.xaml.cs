using AiChatDesktop.ViewModels;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.Highlighting;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AiChatDesktop.Views.Controls;

/// <summary>
/// Логика взаимодействия для CodePanelControl.xaml
/// </summary>
public partial class CodePanelControl : UserControl
{
    private const string CSharpLanguage = "C#";
    private const string JavaScriptLanguage = "JavaScript";
    private const string PythonLanguage = "Python";
    private const string SqlLanguage = "SQL";

    private readonly TextEditor _editor;
    private CodePanelViewModel? _viewModel;

    /// <summary>
    /// Инициализирует экземпляр типа <see cref="CodePanelControl"/>.
    /// </summary>
    public CodePanelControl()
    {
        InitializeComponent();
        _editor = CreateEditor();
        EditorContainer.Child = _editor;
        DataContextChanged += OnDataContextChanged;
    }

    /// <summary>
    /// Создаёт и настраивает экземпляр AvalonEdit.
    /// </summary>
    private static TextEditor CreateEditor()
    {
        return new TextEditor
        {
            ShowLineNumbers = true,
            IsReadOnly = true,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 13,
            Background = new SolidColorBrush(Color.FromRgb(0x1f, 0x1e, 0x1c)),
            Foreground = new SolidColorBrush(Color.FromRgb(0xee, 0xee, 0xee)),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
    }

    /// <summary>
    /// Переподключает редактор к новой ViewModel.
    /// </summary>
    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }

        _viewModel = DataContext as CodePanelViewModel;
        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            _editor.Text = _viewModel.CodeText;
            ApplySyntaxHighlighting(_viewModel.Language);
        }
    }

    /// <summary>
    /// Синхронизирует редактор с изменениями ViewModel.
    /// </summary>
    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_viewModel is null)
        {
            return;
        }

        if (e.PropertyName == nameof(CodePanelViewModel.CodeText)
            && _editor.Text != _viewModel.CodeText)
        {
            _editor.Text = _viewModel.CodeText;
        }
        else if (e.PropertyName == nameof(CodePanelViewModel.Language))
        {
            ApplySyntaxHighlighting(_viewModel.Language);
        }
    }

    /// <summary>
    /// Устанавливает подсветку синтаксиса по идентификатору языка.
    /// </summary>
    private void ApplySyntaxHighlighting(string language)
    {
        var name = language switch
        {
            CSharpLanguage => "C#",
            JavaScriptLanguage => "JavaScript",
            PythonLanguage => "Python",
            SqlLanguage => "TSQL",
            _ => null
        };

        _editor.SyntaxHighlighting = name is null
            ? null
            : HighlightingManager.Instance.GetDefinition(name);
    }
}
