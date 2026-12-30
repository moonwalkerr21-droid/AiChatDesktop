using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace AiChatDesktop.Views
{
    /// <summary>
    /// Логика взаимодействия для InputDialog.xaml
    /// </summary>
    public partial class InputDialog : Window
    {
        public string Value => ValueTextBox.Text;

        public InputDialog(string prompt, string initialValue)
        {
            InitializeComponent();
            PromptTextBlock.Text = prompt;
            ValueTextBox.Text = initialValue;
            Loaded += (_, _) => { ValueTextBox.Focus(); ValueTextBox.SelectAll(); };
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
