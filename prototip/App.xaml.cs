using prototip.Data;
using prototip.Services;
using System.Configuration;
using System.Data;
using System.Windows;

namespace prototip
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                var service = new TelecomService(() => new TelecomDbContext());
                service.CleanupFutureBillingRecords();
            }
            catch
            {
            }
        }
    }
}