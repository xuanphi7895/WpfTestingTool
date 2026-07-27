using Microsoft.Extensions.DependencyInjection;
//using System.Text;
using System.Windows;
//using System.Windows.Controls;
//using System.Windows.Data;
//using System.Windows.Documents;
//using System.Windows.Input;
//using System.Windows.Media;
//using System.Windows.Media.Imaging;
//using System.Windows.Navigation;
//using System.Windows.Shapes;
using WpfTestingTool.Services;
using WpfTestingTool.Converters;
using WpfTestingTool.ViewModels;
using WpfTestingTool.Interfaces;

namespace WpfTestingTool
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            var services = new ServiceCollection();
            ConfigureServices(services);
            var serviceProvider = services.BuildServiceProvider();

            DataContext = serviceProvider.GetRequiredService<MainViewModel>();
        }

        private void ConfigureServices(IServiceCollection services)
        {
            services.AddSingleton<HttpClientService>();
            services.AddSingleton<DatabaseService>();
            services.AddSingleton<BenchmarkService>();
            services.AddSingleton<MemoryProfiler>();
            services.AddSingleton<LoggingService>();
            services.AddSingleton<ExportService>();
            services.AddSingleton<DispatcherTimerService>();
            services.AddSingleton<IDateTimeService, SystemDateTimeService>();
            services.AddSingleton<MainViewModel>();
            services.AddLogging();
        }
    }
}