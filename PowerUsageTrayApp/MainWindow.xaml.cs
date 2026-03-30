using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace PowerUsageTrayApp
{
    public partial class MainWindow : Window
    {
        private readonly DispatcherTimer showTimer;
        private readonly DispatcherTimer hideTimer;
        private DispatcherTimer? maxBlockTimer;
        private readonly Random _random = new Random();

        private bool _requiresSnoozeToDismiss;
        private bool _maxBlockElapsed;

        public MainWindow()
        {
            InitializeComponent();

            showTimer = new DispatcherTimer();
            showTimer.Interval = TimeSpan.FromSeconds(35);
            showTimer.Tick += (_, _) => ShowWindow();

            hideTimer = new DispatcherTimer();
            hideTimer.Interval = TimeSpan.FromSeconds(30);
            hideTimer.Tick += (_, _) => HideWindow();

            showTimer.Start();
        }

        /// <summary>
        /// Idle energy warning: user must snooze or wait for max display time before closing.
        /// </summary>
        public void BeginEnergyWarningPresentation()
        {
            _requiresSnoozeToDismiss = true;
            _maxBlockElapsed = false;
            SnoozePanel.Visibility = Visibility.Visible;
            AfterMaxPanel.Visibility = Visibility.Collapsed;

            showTimer.Stop();
            hideTimer.Stop();

            maxBlockTimer?.Stop();
            maxBlockTimer = new DispatcherTimer { Interval = TimeSpan.FromHours(1) };
            maxBlockTimer.Tick += MaxBlockTimer_OnTick;
            maxBlockTimer.Start();

            RefreshIdleContent();
        }

        private void MaxBlockTimer_OnTick(object? sender, EventArgs e)
        {
            maxBlockTimer?.Stop();
            _maxBlockElapsed = true;
            _requiresSnoozeToDismiss = false;
            SnoozePanel.Visibility = Visibility.Collapsed;
            AfterMaxPanel.Visibility = Visibility.Visible;
            RefreshIdleContent();
            showTimer.Start();
        }

        public bool CanAutoHide()
        {
            if (_requiresSnoozeToDismiss && !_maxBlockElapsed)
            {
                return false;
            }

            if (AfterMaxPanel.Visibility == Visibility.Visible)
            {
                return false;
            }

            return true;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            PositionWindow();
            RefreshIdleContent();
            StartLeafAnimation(Leaf1, 0);
            StartLeafAnimation(Leaf2, 1);
            StartLeafAnimation(Leaf3, 2);
        }

        private void MainWindow_OnClosing(object? sender, CancelEventArgs e)
        {
            if (_requiresSnoozeToDismiss && !_maxBlockElapsed)
            {
                e.Cancel = true;
            }
        }

        private void StartLeafAnimation(System.Windows.Controls.Image leaf, double delay)
        {
            double startX = 250 + _random.Next(-10, 20);

            var fallAnimation = new DoubleAnimation
            {
                From = -50,
                To = LeafCanvas.ActualHeight + 20,
                Duration = TimeSpan.FromSeconds(5 + _random.NextDouble()),
                BeginTime = TimeSpan.FromSeconds(delay),
                RepeatBehavior = RepeatBehavior.Forever
            };

            var swayAnimation = new DoubleAnimationUsingKeyFrames
            {
                Duration = TimeSpan.FromSeconds(5),
                RepeatBehavior = RepeatBehavior.Forever
            };

            swayAnimation.KeyFrames.Add(new EasingDoubleKeyFrame(startX, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0))));
            swayAnimation.KeyFrames.Add(new EasingDoubleKeyFrame(startX - 20, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1))));
            swayAnimation.KeyFrames.Add(new EasingDoubleKeyFrame(startX + 10, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(2))));
            swayAnimation.KeyFrames.Add(new EasingDoubleKeyFrame(startX - 15, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(3))));
            swayAnimation.KeyFrames.Add(new EasingDoubleKeyFrame(startX + 5, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(4))));
            swayAnimation.KeyFrames.Add(new EasingDoubleKeyFrame(startX, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(5))));

            var transform = new TranslateTransform();
            leaf.RenderTransform = transform;
            transform.BeginAnimation(TranslateTransform.YProperty, fallAnimation);
            transform.BeginAnimation(TranslateTransform.XProperty, swayAnimation);
        }

        private void PositionWindow()
        {
            Left = SystemParameters.WorkArea.Right - Width - 20;
            Top = SystemParameters.WorkArea.Bottom - Height - 20;
        }

        private void AnimateWindowIn()
        {
            var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.5));
            BeginAnimation(OpacityProperty, fadeIn);
        }

        private void AnimateWindowOut()
        {
            var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromSeconds(0.5));
            fadeOut.Completed += (_, _) => { Hide(); };
            BeginAnimation(OpacityProperty, fadeOut);
        }

        private void DragChrome_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                try
                {
                    DragMove();
                }
                catch
                {
                    // ignored
                }
            }
        }

        private void MoreInfoButton_Click(object sender, RoutedEventArgs e)
        {
            App.OpenHistoryWindow();
        }

        private void Snooze1Min_Click(object sender, RoutedEventArgs e) => DismissWithSnooze(TimeSpan.FromMinutes(1));

        private void Snooze5Min_Click(object sender, RoutedEventArgs e) => DismissWithSnooze(TimeSpan.FromMinutes(5));

        private void Snooze1Hour_Click(object sender, RoutedEventArgs e) => DismissWithSnooze(TimeSpan.FromHours(1));

        private void DismissWithSnooze(TimeSpan duration)
        {
            SnoozeState.Snooze(duration);
            ClearBlockingUiAndRestartAmbientTimers();
            AnimateWindowOut();
        }

        private void CloseAfterMax_Click(object sender, RoutedEventArgs e)
        {
            AfterMaxPanel.Visibility = Visibility.Collapsed;
            _maxBlockElapsed = false;
            ClearBlockingUiAndRestartAmbientTimers();
            AnimateWindowOut();
        }

        private void ClearBlockingUiAndRestartAmbientTimers()
        {
            _requiresSnoozeToDismiss = false;
            maxBlockTimer?.Stop();
            maxBlockTimer = null;
            SnoozePanel.Visibility = Visibility.Collapsed;
            AfterMaxPanel.Visibility = Visibility.Collapsed;
            showTimer.Interval = TimeSpan.FromSeconds(35);
            hideTimer.Interval = TimeSpan.FromSeconds(30);
            showTimer.Start();
        }

        private void RefreshIdleContent()
        {
            IdleApplicationScanner.ScanResult scan = TrayIconManager.GetLatestScanForDisplay();
            bool warn = IdleApplicationScanner.ShouldWarn(scan);

            IdleSummaryText.Text =
                $"You have been inactive for about {Math.Max(1, (int)Math.Round(scan.UserIdleTime.TotalMinutes))} minute(s). " +
                "Apps you are not actively using can still use CPU, memory, and power.";

            if (scan.BackgroundApps.Count == 0)
            {
                AppsListSection.Visibility = Visibility.Collapsed;
                EmptyAppsPanel.Visibility = Visibility.Visible;
                EmptyAppsHeadline.Text = "All clear";
                EmptyAppsDetail.Text =
                    "No extra background windowed apps were detected. Fewer open windows usually means less wasted energy.";
                SaveEnergyButton.Visibility = Visibility.Collapsed;
            }
            else
            {
                AppsListSection.Visibility = Visibility.Visible;
                EmptyAppsPanel.Visibility = Visibility.Collapsed;
                SaveEnergyButton.Visibility = Visibility.Visible;

                AppsSectionTitle.Text = warn ? "Worth a second look" : "In the background";
                AppsSectionSubtitle.Text = warn
                    ? "These windows are not in the foreground — they may still use CPU and power."
                    : "Open apps you are not actively using. Closing what you do not need saves energy.";

                List<IdleAppListItem> rows = scan.BackgroundApps
                    .Select((line, i) => IdleAppListItem.FromScanLine(line, i + 1, scan.UserIdleTime))
                    .ToList();
                IdleAppsList.ItemsSource = rows;
            }

            if (_requiresSnoozeToDismiss && !_maxBlockElapsed)
            {
                TipFooterText.Text =
                    "Pick a snooze duration below to dismiss this reminder. Alt+F4 and other close gestures are blocked for up to 1 hour.";
            }
            else if (AfterMaxPanel.Visibility == Visibility.Visible)
            {
                TipFooterText.Text = "Use Close window when you are done reading.";
            }
            else
            {
                TipFooterText.Text = warn
                    ? "Closing unused apps saves power and reduces unnecessary work for your PC."
                    : "We scan on an interval and will warn you when this looks wasteful (e.g. after a few minutes idle or several background apps).";
            }
        }

        private void ShowWindow()
        {
            RefreshIdleContent();
            Show();
            AnimateWindowIn();
            if (CanAutoHide())
            {
                hideTimer.Start();
            }
        }

        private void HideWindow()
        {
            if (!CanAutoHide())
            {
                return;
            }

            AnimateWindowOut();
            hideTimer.Stop();
        }

        private void SaveEnergy_Click(object sender, RoutedEventArgs e)
        {
            IdleApplicationScanner.ScanResult scan = TrayIconManager.GetLatestScanForDisplay();
            
            if (scan.BackgroundApps.Count == 0)
            {
                // No apps to close
                return;
            }

            // Close all idle background apps
            List<string> closedApps = CloseIdleApps(scan.BackgroundApps.ToList());

            if (closedApps.Count > 0)
            {
                // Record the energy savings
                EnergySavingsStorage.RecordSavings(closedApps);

                // Show confirmation
                var (totalEnergy, totalCarbon, _, _) = EnergySavingsStorage.GetTotalSavings();
                string energySaved = FormatEnergy(totalEnergy);
                string carbonSaved = FormatCarbon(totalCarbon);
                
                System.Windows.MessageBox.Show(
                    $"You closed {closedApps.Count} background app(s)!\n\n" +
                    $"Estimated savings recorded:\n" +
                    $"• Energy: {energySaved}\n" +
                    $"• Carbon: {carbonSaved}\n\n" +
                    $"View your total savings in 'View idle statistics'.",
                    "Energy Saved!",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                // Refresh the display
                RefreshIdleContent();
            }
        }

        private List<string> CloseIdleApps(List<string> appProcessNames)
        {
            var closedApps = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Get the process names from the full labels (format: "ProcessName (title)")
            foreach (var label in appProcessNames)
            {
                int open = label.IndexOf(" (", StringComparison.Ordinal);
                string procName = open > 0 ? label[..open].Trim() : label.Trim();
                
                if (seen.Contains(procName))
                {
                    continue;
                }
                seen.Add(procName);

                try
                {
                    var processes = Process.GetProcessesByName(procName);
                    foreach (var proc in processes)
                    {
                        try
                        {
                            proc.CloseMainWindow();
                            // Give it a moment to close gracefully
                            if (!proc.HasExited)
                            {
                                proc.Kill(); // Force close if it doesn't respond
                            }
                            if (!closedApps.Contains(procName))
                            {
                                closedApps.Add(procName);
                            }
                        }
                        catch
                        {
                            // Ignore processes we can't close
                        }
                    }
                }
                catch
                {
                    // Ignore processes we can't find
                }
            }

            return closedApps;
        }

        private string FormatEnergy(double wattHours)
        {
            if (wattHours >= 1000)
            {
                return $"{wattHours / 1000:F2} kWh";
            }
            else if (wattHours >= 1)
            {
                return $"{wattHours:F1} Wh";
            }
            else
            {
                return $"{wattHours * 1000:F0} mWh";
            }
        }

        private string FormatCarbon(double grams)
        {
            if (grams >= 1000)
            {
                return $"{grams / 1000:F2} kg";
            }
            else if (grams >= 1)
            {
                return $"{grams:F1} g";
            }
            else
            {
                return $"{grams * 1000:F0} mg";
            }
        }
    }
}
