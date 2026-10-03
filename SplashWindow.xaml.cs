using System;
using System.Windows;
using System.Windows.Media.Animation;

namespace PredatorForge;

public partial class SplashWindow : Window
{
    public SplashWindow()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            var a = new DoubleAnimation(-64, 190, TimeSpan.FromMilliseconds(950))
            {
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
            };
            SplashBarT.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, a);
        };
    }
}
