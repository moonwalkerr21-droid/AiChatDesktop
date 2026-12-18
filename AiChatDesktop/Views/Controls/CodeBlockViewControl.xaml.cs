using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AiChatDesktop.Infrastructure;
using ICSharpCode.AvalonEdit;

namespace AiChatDesktop.Views.Controls;

/// <summary>
/// Блок кода с подсветкой синтаксиса AvalonEdit и автоматической высотой.
/// </summary>
public partial class CodeBlockViewControl : UserControl
{
	/// <summary>
	/// Свойство с текстом кода.
	/// </summary>
	public static readonly DependencyProperty CodeProperty =
		DependencyProperty.Register(
			nameof(Code),
			typeof(string),
			typeof(CodeBlockViewControl),
			new PropertyMetadata(string.Empty, OnCodeOrLanguageChanged));

	/// <summary>
	/// Свойство с идентификатором языка (csharp, python, json и т.д.).
	/// </summary>
	public static readonly DependencyProperty LanguageProperty =
		DependencyProperty.Register(
			nameof(Language),
			typeof(string),
			typeof(CodeBlockViewControl),
			new PropertyMetadata(string.Empty, OnCodeOrLanguageChanged));

	private const double MaxEditorHeight = 420.0;
	private const double MinEditorHeight = 36.0;

	private readonly TextEditor _editor;

	/// <summary>
	/// Текст кода.
	/// </summary>
	public string Code
	{
		get => (string)GetValue(CodeProperty);
		set => SetValue(CodeProperty, value);
	}

	/// <summary>
	/// Идентификатор языка.
	/// </summary>
	public string Language
	{
		get => (string)GetValue(LanguageProperty);
		set => SetValue(LanguageProperty, value);
	}

	/// <summary>
	/// Инициализирует контрол и создаёт редактор AvalonEdit.
	/// </summary>
	public CodeBlockViewControl()
	{
		InitializeComponent();
		_editor = CreateEditor();
		EditorContainer.Child = _editor;
		Loaded += (_, _) => UpdateContentAndHeight();
	}

	private static TextEditor CreateEditor()
	{
		return new TextEditor
		{
			IsReadOnly = true,
			ShowLineNumbers = false,
			WordWrap = false,
			FontFamily = new FontFamily("Cascadia Mono, Consolas, monospace"),
			FontSize = 14,
			Background = new SolidColorBrush(Color.FromRgb(0x1A, 0x1C, 0x20)),
			Foreground = new SolidColorBrush(Color.FromRgb(0xD4, 0xD4, 0xD4)),
			HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			Padding = new Thickness(0),
			BorderThickness = new Thickness(0)
		};
	}

	private static void OnCodeOrLanguageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		((CodeBlockViewControl)d).UpdateContentAndHeight();
	}

	private void UpdateContentAndHeight()
	{
		var newCode = Code ?? string.Empty;
		if (_editor.Text != newCode)
		{
			_editor.Text = newCode;
		}

		AvalonEditDarkTheme.Apply(_editor, Language);
		UpdateHeight();
	}

	private void UpdateHeight()
	{
		var lineHeight = _editor.TextArea.TextView.DefaultLineHeight;
		if (lineHeight <= 0)
		{
			lineHeight = _editor.FontSize * 1.4;
		}

		var lineCount = Math.Max(1, _editor.Document.LineCount);
		var desiredHeight = lineCount * lineHeight + 16;
		_editor.Height = Math.Min(MaxEditorHeight, Math.Max(MinEditorHeight, desiredHeight));
	}
}