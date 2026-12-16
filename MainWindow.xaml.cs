using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using DriverMaster.ViewModels;

namespace DriverMaster;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => PlayWindowAppear();
        StateChanged += (_, _) => UpdateFrameCornerRadius();
        ViewHost.DataContextChanged += (_, _) => PlaySmoothTransition();
        if (DataContext is MainViewModel vm)
        {
            vm.Dialog.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(vm.Dialog.IsOpen) && vm.Dialog.IsOpen)
                    PlayDialogPopIn();
            };
        }
    }

    private bool IsAnimationsEnabled()
        => DataContext is not MainViewModel vm || vm.Settings.EnableAnimations;

    private void UpdateFrameCornerRadius()
    {
        if (WindowState == WindowState.Maximized)
        {
            RootFrame.CornerRadius = new CornerRadius(0);
            RootFrame.Margin = new Thickness(6);
        }
        else
        {
            RootFrame.CornerRadius = new CornerRadius(16);
            RootFrame.Margin = new Thickness(4);
        }
    }

    private void PlayWindowAppear()
    {
        if (!IsAnimationsEnabled()) return;
        var fade = new DoubleAnimation
        {
            From = 0.0,
            To = 1.0,
            Duration = TimeSpan.FromMilliseconds(260),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        RootFrame.BeginAnimation(OpacityProperty, fade);
    }

    private void PlaySmoothTransition()
    {
        if (!IsAnimationsEnabled())
        {
            ViewHost.Opacity = 1.0;
            ViewTranslate.Y = 0.0;
            return;
        }

        var fade = new DoubleAnimation
        {
            From = 0.0,
            To = 1.0,
            Duration = TimeSpan.FromMilliseconds(240),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        var slide = new DoubleAnimation
        {
            From = 14.0,
            To = 0.0,
            Duration = TimeSpan.FromMilliseconds(240),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        ViewHost.BeginAnimation(OpacityProperty, fade);
        ViewTranslate.BeginAnimation(TranslateTransform.YProperty, slide);
    }

    private void PlayDialogPopIn()
    {
        if (!IsAnimationsEnabled()) return;

        var fade = new DoubleAnimation
        {
            From = 0.0,
            To = 1.0,
            Duration = TimeSpan.FromMilliseconds(180),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        var scaleX = new DoubleAnimation
        {
            From = 0.92,
            To = 1.0,
            Duration = TimeSpan.FromMilliseconds(200),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        var scaleY = new DoubleAnimation
        {
            From = 0.92,
            To = 1.0,
            Duration = TimeSpan.FromMilliseconds(200),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        DialogOverlay.BeginAnimation(OpacityProperty, fade);
        DialogScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleX);
        DialogScale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleY);
    }

    private void Minimize_Click(object sender, RoutedEventArgs e)
        => WindowState = WindowState.Minimized;

    private void Maximize_Click(object sender, RoutedEventArgs e)
        => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void Close_Click(object sender, RoutedEventArgs e)
        => Close();
}
