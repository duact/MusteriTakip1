using System.Threading.Tasks;

namespace MusteriTakip1.Services
{
    public interface INotifier
    {
        Task Info(string message, string? title = null);
        Task Error(string message, string? title = null);
    }
}
