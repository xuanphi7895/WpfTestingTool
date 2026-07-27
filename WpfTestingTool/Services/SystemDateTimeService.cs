using WpfTestingTool.Interfaces;

namespace WpfTestingTool.Services
{
    public class SystemDateTimeService : IDateTimeService
    {
        public DateTime GetCurrentTime()
        {
            return DateTime.Now;
        }
    }
}
