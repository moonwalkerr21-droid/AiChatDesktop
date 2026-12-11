using AiChatDesktop.Models.Enums;
using AiChatDesktop.ViewModels;
using System.Windows;

namespace AiChatDesktop.Views
{
    /// <summary>
    /// Логика взаимодействия для NewChatDialog.xaml
    /// </summary>
    public partial class NewChatDialog : Window
    {
        private readonly NewChatDialogViewModel _viewModel;

        public ProviderType SelectedProvider => _viewModel.SelectedProvider;
        public string SelectedModelId => _viewModel.SelectedModelId;

        public NewChatDialog(NewChatDialogViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = viewModel;
            viewModel.DialogResultRequested += OnDialogResultRequested;
        }

        private void OnDialogResultRequested(object? sender, bool result)
        {
            DialogResult = result;
            Close();
        }
    }
}
