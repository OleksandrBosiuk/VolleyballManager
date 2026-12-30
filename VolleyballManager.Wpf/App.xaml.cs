using System.Windows;
using VolleyballManager.Core.Data;
using VolleyballManager.Core.Resources;
using VolleyballManager.Core.Services;
using VolleyballManager.Wpf.Services;
using VolleyballManager.Wpf.ViewModels;

namespace VolleyballManager.Wpf;

public partial class App : Application
{
    private IVolleyballService? _service;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // The texts are loaded in the saved language before the first window is created.
        LanguageSettings.Apply(LanguageSettings.Load());

        // Any unhandled error is shown in a message box instead of closing the app.
        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(Strings.Error_Unexpected + args.Exception.Message, Strings.Title_Error,
                MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        try
        {
            var service = new SqliteVolleyballService(AppDbContext.DefaultDbPath);
            service.Initialize();
            _service = service;
            ShowMainWindow(0);
        }
        catch (Exception ex)
        {
            MessageBox.Show(Strings.Error_DatabaseOpen + ex.Message, Strings.Title_Error,
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }

    private void ShowMainWindow(int tabIndex)
    {
        var viewModel = new MainViewModel(_service!, new MessageBoxDialogService());
        viewModel.SelectedTabIndex = tabIndex;
        // Switch after the click has finished, so the old window is not closed in the middle of it.
        viewModel.LanguageChanged += code => Dispatcher.InvokeAsync(() => ChangeLanguage(code));

        var window = new MainWindow { DataContext = viewModel };
        MainWindow = window;
        window.Show();
    }

    /// <summary>
    /// The texts in the windows are read when a window is created,
    /// so after a language change the main window is opened again (on the same tab).
    /// </summary>
    private void ChangeLanguage(string code)
    {
        LanguageSettings.Save(code);
        LanguageSettings.Apply(code);

        var oldWindow = MainWindow;
        int tabIndex = (oldWindow?.DataContext as MainViewModel)?.SelectedTabIndex ?? 0;
        ShowMainWindow(tabIndex);
        oldWindow?.Close();
    }
}
