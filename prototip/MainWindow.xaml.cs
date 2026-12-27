using System.Windows;
using prototip.ViewModels;

namespace prototip
{
    public partial class MainWindow : Window
    {
        public MainWindow(int loggedInClientId)
        {
            InitializeComponent();
            DataContext = new MainViewModel(loggedInClientId);
        }
    }
}