using System.Windows;
using System.Windows.Media.Animation;

namespace DriverMaster;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        ViewHost.DataContextChanged += (_, _) => PlaySmoothTransition();
    }

    private void PlaySmoothTransition()
    {
        var fade = new DoubleAnimation
        {
            From = 0.0,
            To = 1.0,
            Duration = TimeSpan.FromMilliseconds(220),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        var slide = new DoubleAnimation
        {
            From = 10.0,
            To = 0.0,
            Duration = TimeSpan.FromMilliseconds(220),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        ViewHost.BeginAnimation(OpacityProperty, fade);
        ViewTranslate.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty, slide);
    }

    private void Minimize_Click(object sender, RoutedEventArgs e)
        => WindowState = WindowState.Minimized;

    private void Maximize_Click(object sender, RoutedEventArgs e)
        => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void Close_Click(object sender, RoutedEventArgs e)
        => Close();
}
