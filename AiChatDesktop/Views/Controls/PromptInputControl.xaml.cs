using AiChatDesktop.Models;
using AiChatDesktop.ViewModels;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace AiChatDesktop.Views.Controls;

/// <summary>
/// Логика взаимодействия для PromptInputControl.xaml
/// </summary>
public partial class PromptInputControl : UserControl
{
    private const long MaxAttachmentSizeBytes = 5L * 1024 * 1024;

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".cs", ".py", ".js", ".json", ".sql", ".txt", ".xaml", ".xml", ".md", ".html", ".css"
    };

    public PromptInputControl()
    {
        InitializeComponent();
    }

    private void OnPreviewDragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Copy;
            DropOverlay.Visibility = Visibility.Visible;
            e.Handled = true;         
        }
        else
        {
            e.Effects = DragDropEffects.None;
            DropOverlay.Visibility = Visibility.Collapsed;
        }
    }

    private void OnPreviewDragLeave(object sender, DragEventArgs e)
    {
        if (sender is FrameworkElement fe)
        {
            var p = e.GetPosition(fe);
            if (p.X < 0 || p.Y < 0 || p.X > fe.ActualWidth || p.Y > fe.ActualHeight)
            {
                DropOverlay.Visibility = Visibility.Collapsed;
            }
        }
    }

    private void OnPreviewDrop(object sender, DragEventArgs e)
    {
        DropOverlay.Visibility = Visibility.Collapsed;

        if (!e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            return;
        }

        if (DataContext is not PromptInputViewModel vm)
        {
            return;
        }

        if (e.Data.GetData(DataFormats.FileDrop) is not string[] files)
        {
            return;
        }

        foreach (var filePath in files)
        {
            var att = TryCreateAttachment(filePath);
            if (att != null)
            {
                vm.AttachFileCommand.Execute(att);
            }
        }
        e.Handled = true;
    }

    private static Attachment? TryCreateAttachment(string filePath)
    {
        try
        {
            if (!AllowedExtensions.Contains(Path.GetExtension(filePath)))
            {
                return null;
            }

            var info = new FileInfo(filePath);
            if (info.Length > MaxAttachmentSizeBytes)
            {
                return null;
            }

            return new Attachment
            {
                FileName = Path.GetFileName(filePath),
                Content = File.ReadAllText(filePath),
                SizeBytes = info.Length
            };
        }
        catch
        {
            return null;
        }
    }

    private void PromptTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
        {
            return;
        }

        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            return;
        }

        e.Handled = true;
        if (DataContext is PromptInputViewModel vm)
        {
            vm.SendCommand.Execute(null);
        }
    }

    private void Attachment_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: Attachment att })
        {
            var mainVm = Window.GetWindow(this)?.DataContext as MainViewModel;
            mainVm?.OpenAttachmentCommand.Execute(att);
            e.Handled = true;
        }
    }
}
