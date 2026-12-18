using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AiChatDesktop.Infrastructure;
using AiChatDesktop.ViewModels;
using ICSharpCode.AvalonEdit;

namespace AiChatDesktop.Views.Controls;

/// <summary>
/// Правая панель кода на базе AvalonEdit.
/// </summary>
public partial class CodePanelControl : UserControl
{
	private readonly TextEditor _editor;
	private CodePanelViewModel? _viewModel;

	/// <summary>
	/// Создаёт редактор AvalonEdit и подписывается на изменение DataContext.
	/// </summary>
	public CodePanelControl()
	{
		InitializeComponent();
		_editor = CreateEditor();
		EditorContainer.Child = _editor;
		DataContextChanged += OnDataContextChanged;
	}

	private static TextEditor CreateEditor()
	{
		return new TextEditor
		{
			ShowLineNumbers = true,
			IsReadOnly = true,
			FontFamily = new FontFamily("Cascadia Mono, Consolas, monospace"),
			FontSize = 13,
			Background = new SolidColorBrush(Color.FromRgb(0x1F, 0x1E, 0x1C)),
			Foreground = new SolidColorBrush(Color.FromRgb(0xEE, 0xEE, 0xEE)),
			HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto
		};
	}

	private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
	{
		if (_viewModel is not null)
		{
			_viewModel.PropertyChanged -= OnViewModelPropertyChanged;
		}

		_viewModel = DataContext as CodePanelViewModel;
		if (_viewModel is null)
		{
			return;
		}

		_viewModel.PropertyChanged += OnViewModelPropertyChanged;
		_editor.Text = _viewModel.CodeText;
		ApplySyntaxHighlighting(_viewModel.Language);
	}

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

	private void ApplySyntaxHighlighting(string language)
	{
		AvalonEditDarkTheme.Apply(_editor, language);
	}
}