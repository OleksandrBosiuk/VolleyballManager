using System.Windows;

namespace VolleyballManager.Wpf.Services;

public class MessageBoxDialogService : IDialogService
{
    public bool Confirm(string message) =>
        MessageBox.Show(message, "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
}
