using System;
using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace PowerUsageTrayApp
{
    public partial class MainWindow : Window
    {
        private DispatcherTimer autoCloseTimer;
        private const int AutoCloseSeconds = 15;
        private bool isShowing = false;

        public MainWindow()
        {
            InitializeComponent();
            InitializeAutoCloseTimer();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            PositionWindow();
        }

        private void PositionWindow()
        {
            this.Left = SystemParameters.WorkArea.Right - this.Width - 20;
            this.Top = SystemParameters.WorkArea.Bottom - this.Height - 20;
        }

        private void InitializeAutoCloseTimer()
        {
            autoCloseTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            autoCloseTimer.Tick += AutoCloseTick;
        }

        private void RestartAutoCloseTimer()
        {
            AutoCloseProgressBar.Value = 0;
            autoCloseTimer.Start();
        }

        private void AutoCloseTick(object sender, EventArgs e)
        {
            AutoCloseProgressBar.Value += 100.0 / AutoCloseSeconds;
            if (AutoCloseProgressBar.Value >= 100)
            {
                autoCloseTimer.Stop();
                AnimateWindowOut();
            }
        }

        public void ShowWarning()
        {
            if (isShowing) return;

            isShowing = true;
            RestartAutoCloseTimer();
            this.Show();
            this.Activate();
            AnimateWindowIn();
        }

        private void AnimateWindowIn()
        {
            DoubleAnimation fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.5));
            this.BeginAnimation(Window.OpacityProperty, fadeIn);
        }

        private void AnimateWindowOut()
        {
            DoubleAnimation fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromSeconds(0.5));
            fadeOut.Completed += (s, e) =>
            {
                this.Hide();
                isShowing = false;
            };
            this.BeginAnimation(Window.OpacityProperty, fadeOut);
        }

        private void MoreInfoButton_Click(object sender, RoutedEventArgs e)
        {
            App.OpenHistoryWindow();
        }
    }
}
