using System.Windows;
using VolleyballManager.Wpf.ViewModels;

namespace VolleyballManager.Wpf
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            DataContext = new MainViewModel();
        }
    }
}