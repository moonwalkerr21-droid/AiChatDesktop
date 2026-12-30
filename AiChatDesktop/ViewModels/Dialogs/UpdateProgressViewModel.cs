using AiChatDesktop.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AiChatDesktop.ViewModels.Dialogs;

/// <summary>
/// ViewModel окна процесса установки обновления.
/// </summary>
public sealed class UpdateProgressViewModel : ObservableObject
{
    #region Data
    private string _status = "Подготовка обновления...";
    private string _errorMessage = string.Empty;
    private double _progressValue;
    private bool _isCompleted;
    #endregion

    #region Properties
    /// <summary>
    /// Текст текущей операции.
    /// </summary>
    public string Status
    {
        get => _status;
        private set => SetProperty(ref _status, value);
    }

    /// <summary>
    /// Текст ошибки установки.
    /// </summary>
    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    /// <summary>
    /// Прогресс выполнения в процентах.
    /// </summary>
    public double ProgressValue
    {
        get => _progressValue;
        private set => SetProperty(ref _progressValue, Math.Clamp(value, 0, 100));
    }

    /// <summary>
    /// Признак завершения процесса подготовки обновления.
    /// </summary>
    public bool IsCompleted
    {
        get => _isCompleted;
        private set => SetProperty(ref _isCompleted, value);
    }

    /// <summary>
    /// Признак наличия ошибки.
    /// </summary>
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    #endregion

    #region Public
    /// <summary>
    /// Обновляет отображаемое состояние установки.
    /// </summary>
    public void Report(UpdateProgressInfo progressInfo)
    {
        ArgumentNullException.ThrowIfNull(progressInfo);

        Status = progressInfo.Status;
        ProgressValue = progressInfo.Progress * 100;
    }

    /// <summary>
    /// Отображает ошибку и разрешает закрытие окна.
    /// </summary>
    public void Fail(string errorMessage)
    {
        Status = "Не удалось подготовить обновление.";
        ErrorMessage = errorMessage;
        IsCompleted = true;
    }
    #endregion
}