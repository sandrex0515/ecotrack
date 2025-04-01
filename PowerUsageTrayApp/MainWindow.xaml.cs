using System.Net.Http;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Controls;
using System.Windows.Threading;
using Newtonsoft.Json.Linq;


namespace PowerUsageTrayApp
{
    public partial class MainWindow : Window
    {
        private DispatcherTimer showTimer;
        private DispatcherTimer hideTimer;
        private bool isShowing = false;
        private Random _random = new Random(); // ✅ Declare _random at the class level

        public MainWindow()
        {
            InitializeComponent();

            // Timer to show the window every 1 minute
            showTimer = new DispatcherTimer();
            showTimer.Interval = TimeSpan.FromSeconds(10); // Show every 1 minute
            showTimer.Tick += (s, e) => ShowWindow();

            // Timer to hide the window after 30 seconds
            hideTimer = new DispatcherTimer();
            hideTimer.Interval = TimeSpan.FromSeconds(30); // Hide after 30 seconds
            hideTimer.Tick += (s, e) => HideWindow();

            showTimer.Start(); // Start the automatic popup behavior
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            PositionWindow();
            LoadData();
            // ✅ Use the correct WPF Image type
            StartLeafAnimation(Leaf1, 0);
            StartLeafAnimation(Leaf2, 1);
            StartLeafAnimation(Leaf3, 2);
        }

        private void StartLeafAnimation(System.Windows.Controls.Image leaf, double delay)
        {
            double startX = 250 + _random.Next(-10, 20); // ✅ Use _random now correctly defined

            // Falling animation (Y movement)
            var fallAnimation = new DoubleAnimation
            {
                From = -50,
                To = LeafCanvas.ActualHeight + 20,
                Duration = TimeSpan.FromSeconds(5 + _random.NextDouble()), // ✅ Use _random
                BeginTime = TimeSpan.FromSeconds(delay),
                RepeatBehavior = RepeatBehavior.Forever
            };

            // Swaying animation (X movement)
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

            // Apply animations to transforms
            var transform = new TranslateTransform();
            leaf.RenderTransform = transform;
            transform.BeginAnimation(TranslateTransform.YProperty, fallAnimation);
            transform.BeginAnimation(TranslateTransform.XProperty, swayAnimation);
        }

        private void PositionWindow()
        {
            this.Left = SystemParameters.WorkArea.Right - this.Width - 20;
            this.Top = SystemParameters.WorkArea.Bottom - this.Height - 20;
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

        private async void LoadData()
        {
            string apiUrl = "https://udieu1gatf.execute-api.ap-southeast-1.amazonaws.com/sandrex";
            HttpClient client = new HttpClient();

            try
            {
                var response = await client.GetStringAsync(apiUrl);
                var jsonData = JObject.Parse(response);
                var deviceData = jsonData["deviceData"].ToList();

                var currentDate = DateTime.Now.Date;

                var todaysData = deviceData
                    .Where(item => DateTime.Parse(item["timestamp"].ToString()).Date == currentDate)
                    .ToList();

                double totalChargingEnergy = todaysData.Sum(item => (double)item["chargingEnergy"]);
                double totalCarbonEmissionFromCharging = todaysData.Sum(item => (double)item["carbonEmissionFromCharging"]);
                double totalWastedEnergy = todaysData.Sum(item => (double)item["wastedEnergy"]);
                double totalCarbonEmissionFromWastedEnergy = todaysData.Sum(item => (double)item["carbonEmissionFromWastedEnergy"]);

                PowerConsumptionText.Text = $"Power Consumption: {totalChargingEnergy:F4} kWh";
                CarbonEmissionText.Text = $"Carbon Emission: {totalCarbonEmissionFromCharging:F4} kg CO2";
                WastedEnergyText.Text = $"Wasted Energy: {totalWastedEnergy:F4} kWh";
                CarbonEmissionFromWastedEnergyText.Text = $"Carbon Emission from Wasted Energy: {totalCarbonEmissionFromWastedEnergy:F4} kg CO2";

                // Convert carbon emissions to real-world equivalents
                double carbonEmissionCarEquivalent = totalWastedEnergy + totalCarbonEmissionFromCharging * 4.1; // 1 kg CO2 = 4.1 miles of car driving
                double carbonEmissionTreeEquivalent = totalWastedEnergy + totalCarbonEmissionFromCharging / 22; // 1 tree absorbs 22 kg CO2 per year
                double carbonEmissionSmartphoneEquivalent = totalWastedEnergy + totalCarbonEmissionFromCharging * 10; // 1 smartphone charge ≈ 0.1 kg CO2
                double carbonEmissionLightBulbEquivalent = totalWastedEnergy + totalCarbonEmissionFromCharging * 0.8; // 1 light bulb ≈ 0.08 kg CO2 per hour

                CarbonEmissionCarEquivalent.Text = $"Equivalent to driving {carbonEmissionCarEquivalent:F1} km in your car.";
                CarbonEmissionSmartphoneEquivalent.Text = $"Equivalent to charging your smartphone {carbonEmissionSmartphoneEquivalent:F1} times.";
                CarbonEmissionLightBulbEquivalent.Text = $"Equivalent to using a light bulb for {carbonEmissionLightBulbEquivalent:F1} hours.";
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show("Failed to fetch data: " + ex.Message);
            }
        }
        private void ShowWindow()
        {
            this.Show();
            AnimateWindowIn();  // Optional: Add fade-in animation
            hideTimer.Start();  // Start the hide timer
        }

        private void HideWindow()
        {
            AnimateWindowOut(); // Optional: Add fade-out animation
            hideTimer.Stop();   // Stop the hide timer after hiding
        }
    }
}
