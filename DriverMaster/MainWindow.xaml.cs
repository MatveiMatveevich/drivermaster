using System.Windows;
using DriverMaster.ViewModels;

namespace DriverMaster;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
    }
}
