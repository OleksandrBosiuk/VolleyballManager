using System.Windows;
using VolleyballManager.Core.Data;
using VolleyballManager.Wpf.Services;
using VolleyballManager.Wpf.ViewModels;

namespace VolleyballManager.Wpf;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Any unhandled error is shown in a message box instead of closing the app.
        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show("An error occurred:\n" + args.Exception.Message, "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        try
        {
            var service = new SqliteVolleyballService(AppDbContext.DefaultDbPath);
            service.Initialize();

            var window = new MainWindow
            {
                DataContext = new MainViewModel(service, new MessageBoxDialogService())
            };
            window.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not open the database:\n" + ex.Message, "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }
}
