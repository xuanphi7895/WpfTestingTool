using System.Windows.Threading;

namespace WpfTestingTool.Services
{
    public class DispatcherTimerService
    {
        private DispatcherTimer _timer;

        public DispatcherTimerService()
        {
            _timer = new DispatcherTimer();
        }
        public string SetupTimer()
        {

            // Set the interval to check/update every 1 second
            _timer.Interval = TimeSpan.FromSeconds(1);

            // Link the tick event handler
            _timer.Tick += Timer_Tick;

            // Start the timer loop
            _timer.Start();

            // Optional: Run immediately so the UI doesn't wait 1 second for the first tick
            return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            UpdateDateTimeDisplay();
        }

        private string UpdateDateTimeDisplay()
        {
            // Format options: "G" (General), "yyyy-MM-dd HH:mm:ss", "T" (Long time)
            return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        }

    }

}
