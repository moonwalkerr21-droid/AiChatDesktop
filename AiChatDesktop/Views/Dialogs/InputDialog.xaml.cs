using AiChatDesktop.Themes;
using System.Windows;

namespace AiChatDesktop.Views.Dialogs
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
            DialogAppearance.UseDarkCaption(this);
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
