// Path: MusteriTakip1/Pages/LoginPage.xaml.cs
using System.Globalization;
using System.Threading;

namespace MusteriTakip1.Pages;

public partial class LoginPage : ContentPage
{
    public LoginPage()
    {
        InitializeComponent();

        // Burada kültürü TR'ye zorlamıyoruz; App ctor'da kayıtlı tercih zaten uygulanıyor.
        ReloadTexts();
    }

    private void OnLanguageButtonClicked(object? sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is string cultureCode)
        {
            try
            {
                // Uygulama genel kültürünü ayarla ve tercihi kaydet
                App.SetAppCulture(cultureCode);

                // Mevcut sayfadaki metinleri anında güncelle
                ReloadTexts();
            }
            catch
            {
                // Geçersiz kültür kodu gelirse mevcut kültürü koru
            }
        }
    }

    /// <summary>
    /// Sayfadaki tüm statik metinleri mevcut kültüre göre günceller.
    /// Şimdilik yerleşik küçük bir sözlük kullanılıyor (ileride RESX'e taşınacak).
    /// </summary>
    private void ReloadTexts()
    {
        var c = Thread.CurrentThread.CurrentUICulture.TwoLetterISOLanguageName;

        // Basit sözlük
        string T(string tr, string nl, string en) =>
            c switch
            {
                "nl" => nl,
                "en" => en,
                _ => tr
            };

        Title = T("Giriş", "Inloggen", "Sign In");
        TitleLabel.Text = T("Giriş", "Inloggen", "Sign In");
        SubtitleLabel.Text = T("Kullanıcı Girişi", "Gebruikersinlog", "User Login");

        UsernameLabel.Text = T("Kullanıcı adı", "Gebruikersnaam", "Username");
        UserEntry.Placeholder = T("kullanici@ornek", "gebruiker@voorbeeld", "user@example");

        PasswordLabel.Text = T("Şifre", "Wachtwoord", "Password");
        PassEntry.Placeholder = T("••••••••", "••••••••", "••••••••");

        LoginButton.Text = T("Giriş Yap", "Inloggen", "Sign In");

        LanguageCaptionLabel.Text = T("Dil / Taal / Language", "Taal / Language", "Language");
    }

    private async void OnLogin(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(UserEntry.Text) || string.IsNullOrWhiteSpace(PassEntry.Text))
        {
            var c = Thread.CurrentThread.CurrentUICulture.TwoLetterISOLanguageName;
            var title = c == "nl" ? "Ontbrekend" : c == "en" ? "Missing" : "Eksik";
            var msg = c == "nl" ? "Gebruikersnaam en wachtwoord zijn vereist." :
                      c == "en" ? "Username and password are required." :
                                  "Kullanıcı adı ve şifre zorunlu.";
            var ok = "OK";

            await DisplayAlert(title, msg, ok);
            return;
        }

        // Giriş başarılı
        Application.Current!.MainPage = new AppShell();
        await Shell.Current.GoToAsync("//menu");
    }
}
