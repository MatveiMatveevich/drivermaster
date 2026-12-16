using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DriverMaster.Models;
using DriverMaster.ViewModels;

namespace DriverMaster.Views;

public partial class DriversView : UserControl
{
    public DriversView()
    {
        InitializeComponent();
    }

    private void DriverCard_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is DriverUpdate drv && DataContext is DriversViewModel vm)
        {
            vm.SelectedDriver = drv;
        }
    }
}
