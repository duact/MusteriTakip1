using System.Linq;
using CommunityToolkit.Maui.Core; // gerekirse kaldırılabilir
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;

namespace MusteriTakip1.Behaviors
{
    /// <summary>
    /// NL posta kodu biçimlendirici: "dddd XX" (örn. 3025 TN)
    /// - Otomatik boşluk ekler
    /// - Harfleri büyütür
    /// - İmleci (cursor) sonda tutar (Android'de sola zıplamayı engeller)
    /// </summary>
    public sealed class PostcodeFormatterBehavior : Behavior<Entry>
    {
        private bool _suppress;

        protected override void OnAttachedTo(Entry entry)
        {
            base.OnAttachedTo(entry);
            entry.IsTextPredictionEnabled = false;
            entry.IsSpellCheckEnabled = false;
            entry.MaxLength = 7; // "3025 TN"

            entry.TextChanged += OnTextChanged;
        }

        protected override void OnDetachingFrom(Entry entry)
        {
            entry.TextChanged -= OnTextChanged;
            base.OnDetachingFrom(entry);
        }

        private void OnTextChanged(object? sender, TextChangedEventArgs e)
        {
            if (_suppress || sender is not Entry entry) return;

            string raw = e.NewTextValue ?? string.Empty;

            // Sıralarını BOZMADAN 4 rakam + 2 harf topla
            var digits = new string(raw.Where(char.IsDigit).Take(4).ToArray());
            var letters = new string(raw.Where(char.IsLetter).Take(2).ToArray());

            string formatted = digits;
            if (digits.Length == 4 && letters.Length > 0)
                formatted += " ";
            formatted += letters.ToUpperInvariant();

            if (formatted == raw) return;

            _suppress = true;
            entry.Text = formatted;

            // İmleci sona taşı (Android giriş hatasını engeller)
            MainThread.BeginInvokeOnMainThread(() =>
            {
                try
                {
                    entry.CursorPosition = formatted.Length;
                    entry.SelectionLength = 0;
                }
                finally { _suppress = false; }
            });
        }
    }
}
