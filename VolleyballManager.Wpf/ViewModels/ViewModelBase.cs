using VolleyballManager.Core.Rules;
using VolleyballManager.Core.Services;
using VolleyballManager.Wpf.Services;

namespace VolleyballManager.Wpf.ViewModels;

/// <summary>
/// Shared by all tabs: data access, the confirmation dialog
/// and the message line under the form (green = success, red = error).
/// </summary>
public abstract class ViewModelBase : ObservableObject
{
    private string _errorMessage = string.Empty;
    private string _statusMessage = string.Empty;

    protected ViewModelBase(IVolleyballService service, IDialogService dialogs)
    {
        Service = service;
        Dialogs = dialogs;
    }

    protected IVolleyballService Service { get; }
    protected IDialogService Dialogs { get; }

    /// <summary>Raised after any successful change, so the window header can update its counters.</summary>
    public event Action? DataChanged;

    public string ErrorMessage
    {
        get => _errorMessage;
        set => SetProperty(ref _errorMessage, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>Reload data from the database.</summary>
    public abstract void Refresh();

    /// <summary>Shows the result of a rule check. Returns true if it succeeded.</summary>
    protected bool Show(RuleResult result)
    {
        ErrorMessage = result.IsValid ? string.Empty : result.ToString();
        StatusMessage = result.IsValid ? result.Message : string.Empty;
        if (result.IsValid)
        {
            DataChanged?.Invoke();
        }

        return result.IsValid;
    }

    protected void ShowError(string message)
    {
        ErrorMessage = message;
        StatusMessage = string.Empty;
    }
}
