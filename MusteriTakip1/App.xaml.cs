// Path: MusteriTakip1/App.xaml.cs
using System;
using System.Globalization;
using System.Threading;
using Microsoft.Maui.Storage;                 // Preferences
using MusteriTakip1.Pages;                   // LoginPage
using MusteriTakip1.Resources.Languages;     // AppResources
using Microsoft.Maui.ApplicationModel;       // MainThread

namespace MusteriTakip1;

public partial class App : Application
{
    /// <summary>Sayfaların abone olduğu dil değişikliği olayı.</summary>
    public static event EventHandler<CultureInfo>? CultureChanged;

    /// <summary>Uygulamanın o anki UI kültürü.</summary>
    public static CultureInfo CurrentUiCulture =>
        CultureInfo.DefaultThreadCurrentUICulture ?? CultureInfo.CurrentUICulture;

    private const string PrefKey = "Culture";

    public App()
    {
        InitializeComponent();

        // Kayıtlı dil tercihini yükle (yoksa TR).
        var saved = Preferences.Get(PrefKey, "tr");
        SetAppCulture(saved);

        // Uygulama Login ekranıyla başlasın.
        MainPage = new LoginPage();
    }

    /// <summary>
    /// Uygulama genelinde kültürü değiştirir ve tercihi kaydeder.
    /// </summary>
    public static void SetAppCulture(string cultureCode)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(cultureCode))
                cultureCode = "tr";

            var ci = new CultureInfo(cultureCode);
            ApplyCulture(ci);
        }
        catch
        {
            // Geçersiz kültür adı gelirse TR'ye düş.
            ApplyCulture(new CultureInfo("tr"));
        }
    }

    /// <summary>
    /// CultureInfo ile kültür değiştirmenin kısayolu.
    /// </summary>
    public static void SetAppCulture(CultureInfo culture) => ApplyCulture(culture);

    private static void ApplyCulture(CultureInfo ci)
    {
        // Thread ve varsayılan kültürler
        CultureInfo.DefaultThreadCurrentCulture = ci;
        CultureInfo.DefaultThreadCurrentUICulture = ci;
        Thread.CurrentThread.CurrentCulture = ci;
        Thread.CurrentThread.CurrentUICulture = ci;

        // RESX için kültürü ayarla
        AppResources.Culture = ci;

        // Tercihi kaydet
        Preferences.Set(PrefKey, ci.Name);

        // Dinleyenleri UI thread üzerinden bilgilendir
        MainThread.BeginInvokeOnMainThread(() =>
        {
            CultureChanged?.Invoke(Current, ci);
        });
    }
}
