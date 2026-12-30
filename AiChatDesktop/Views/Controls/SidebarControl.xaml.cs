using AiChatDesktop.Core.Models;
using AiChatDesktop.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace AiChatDesktop.Views.Controls;

/// <summary>
/// Логика взаимодействия для SidebarControl.xaml
/// </summary>
public partial class SidebarControl : UserControl
{
    public SidebarControl()
    {
        InitializeComponent();
    }

    private void OnRenameVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is TextBox { DataContext: Chat { IsEditingTitle: true } } editor && (bool)e.NewValue)
        {
            editor.Focus();
            editor.SelectAll();
        }
    }

    private void TitleTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (sender is not TextBox textBox || textBox.DataContext is not Chat chat)
        {
            return;
        }

        if (DataContext is not SidebarViewModel vm)
        {
            return;
        }

        if (e.Key == Key.Enter)
        {
            vm.SaveRenameCommand.Execute(chat);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            vm.CancelRenameCommand.Execute(chat);
            e.Handled = true;
        }
    }

    private void TitleTextBox_LostFocus(object sender, System.Windows.RoutedEventArgs e)
    {
        if (sender is TextBox textBox && textBox.DataContext is Chat chat && DataContext is SidebarViewModel vm)
        {
            vm.SaveRenameCommand.Execute(chat);
        }
    }
}
