using System;
using System.Threading.Tasks;
using MusteriTakip1.Models;

namespace MusteriTakip1.Services
{
    /// <summary>
    /// Açılıştaki hızlı kontrol ekranında kullanılan örnek “self test”.
    /// Burada yalnızca Guid ile int karşılaştırma hatalarını önleyecek küçük düzenleme var.
    /// </summary>
    public static class PreflightDiagnostics
    {
        public static Task<bool> SampleIdCheckAsync(Customer customer)
        {
            // Önceden: customer.Id (int) == Guid.Empty → derleme hatası
            // Artık Id = Guid, dolayısıyla aşağıdaki kontrol geçerli:
            var ok = customer != null && customer.Id != Guid.Empty;
            return Task.FromResult(ok);
        }
    }
}
