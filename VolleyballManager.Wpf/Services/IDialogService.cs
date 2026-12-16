namespace VolleyballManager.Wpf.Services;

/// <summary>
/// Yes/No dialog. The interface keeps view models independent of MessageBox
/// (so view models can be tested without opening a window).
/// </summary>
public interface IDialogService
{
    bool Confirm(string message);
}
