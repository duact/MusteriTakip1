// Path: Services/CultureProvider.cs
using System.Globalization;
using System.Threading;

namespace MusteriTakip1.Services
{
    /// <summary>
    /// Kültür/kültüre bağlı biçimlendirmeleri tek yerden verir.
    /// </summary>
    public static class CultureProvider
    {
        /// <summary>
        /// Para birimi için tercih edilen kültür.
        /// Şimdilik NL varsayılan; istenirse kullanıcı ayarına bağlanabilir.
        /// </summary>
        public static CultureInfo CurrencyCulture =>
            CultureInfo.GetCultureInfo("nl-NL");

        /// <summary>
        /// Metin/etiket vb. için aktif UI kültürü.
        /// </summary>
        public static CultureInfo UiCulture =>
            Thread.CurrentThread.CurrentUICulture;

        /// <summary>
        /// Sayısal giriş/çıkışlarda (virgül/nokta) TR tercih edilirse.
        /// </summary>
        public static CultureInfo NumericCultureTr =>
            CultureInfo.GetCultureInfo("tr-TR");
    }
}
