using System.Threading.Tasks;
using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;

namespace MusteriTakip1.Services
{
    /// <summary>
    /// Platform-uyumlu bildirim ve log arayüzü.
    /// Önce ILogger ile kaydeder; mümkünse Toast gösterir,
    /// olmazsa DisplayAlert'e geri düşer.
    /// </summary>
    public sealed class Notifier : INotifier
    {
        private readonly ILogger<Notifier> _logger;

        public Notifier(ILogger<Notifier> logger) => _logger = logger;

        public async Task Info(string message, string? title = null)
        {
            _logger.LogInformation("{Title}: {Message}", title ?? "INFO", message);
            if (!await TryToastAsync(message, longDuration: false))
                await AlertAsync(title ?? "Bilgi", message);
        }

        public async Task Error(string message, string? title = null)
        {
            _logger.LogError("{Title}: {Message}", title ?? "HATA", message);
            if (!await TryToastAsync(message, longDuration: true))
                await AlertAsync(title ?? "Hata", message);
        }

        private static async Task<bool> TryToastAsync(string message, bool longDuration)
        {
            try
            {
                var toast = Toast.Make(message, longDuration ? ToastDuration.Long : ToastDuration.Short);
                // CS1503 fix: Func<Task> overload'ına yönlendir
                await MainThread.InvokeOnMainThreadAsync(async () => await toast.Show());
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static async Task AlertAsync(string title, string message)
        {
            try
            {
                if (Application.Current?.MainPage is Page page)
                    await MainThread.InvokeOnMainThreadAsync(() => page.DisplayAlert(title, message, "Tamam"));
            }
            catch
            {
                // sessiz düş
            }
        }
    }
}
