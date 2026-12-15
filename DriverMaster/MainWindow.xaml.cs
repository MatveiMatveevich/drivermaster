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

    private void NavScan_Click(object sender, RoutedEventArgs e) => Pages.SelectedIndex = 0;
    private void NavUpdates_Click(object sender, RoutedEventArgs e) => Pages.SelectedIndex = 1;
    private void NavDevices_Click(object sender, RoutedEventArgs e) => Pages.SelectedIndex = 2;
    private void NavLog_Click(object sender, RoutedEventArgs e) => Pages.SelectedIndex = 3;
}
