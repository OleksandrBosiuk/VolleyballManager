using System.Windows.Input;

namespace VolleyballManager.Wpf.ViewModels;

/// <summary>Button command: calls the given method when clicked.</summary>
public class RelayCommand : ICommand
{
    private readonly Action _execute;

    public RelayCommand(Action execute)
    {
        _execute = execute;
    }

    // Buttons are always enabled: if an action is not allowed, the rules return a clear error.
    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    public bool CanExecute(object? parameter) => true;

    public void Execute(object? parameter) => _execute();
}
