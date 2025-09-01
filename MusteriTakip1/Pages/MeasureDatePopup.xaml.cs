using CommunityToolkit.Maui.Views;
using Microsoft.Maui.Controls;
using System;
using System.Threading;

namespace MusteriTakip1.Pages
{
    public partial class MeasureDatePopup : Popup
    {
        public MeasureDatePopup(DateTime defaultDate, string? titleText = null)
        {
            InitializeComponent();

            // Çok dilli başlık ve buton metinleri
            LblTitle.Text = string.IsNullOrWhiteSpace(titleText) ? T("Ölçü Tarihi", "Datum", "Date") : titleText;
            BtnCancel.Text = T("İptal", "Annuleren", "Cancel");
            BtnOk.Text = T("Tamam", "OK", "OK");

            // Tarih ilk değer
            Picker.Date = defaultDate.Date;

            // (İsteğe bağlı) tarih sınırları — bugün öncesine de izin veriyoruz (eski kayıtlar için)
            Picker.MinimumDate = DateTime.Today.AddYears(-10);
            Picker.MaximumDate = DateTime.Today.AddYears(10);

            // Popup boyutu
            Size = new Microsoft.Maui.Graphics.Size(560, 220);
        }

        private void OnCancel(object? sender, EventArgs e) => Close(null);

        private void OnOk(object? sender, EventArgs e) => Close(Picker.Date);

        private static string T(string tr, string nl, string en) =>
            Thread.CurrentThread.CurrentUICulture.TwoLetterISOLanguageName switch
            {
                "nl" => nl,
                "en" => en,
                _ => tr
            };
    }
}
