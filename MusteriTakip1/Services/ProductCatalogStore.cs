// Path: MusteriTakip1/Services/ProductCatalogStore.cs
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Maui.Storage;

namespace MusteriTakip1.Services
{
    /// <summary>
    /// Uygulama genelinde kullanılan ürün katalog store'u (kalıcı JSON + otomatik ürün no).
    /// </summary>
    public sealed class ProductCatalogStore
    {
        // ---------- Model ----------
        public sealed class ProductItem
        {
            public string? UrunNo { get; set; }        // stok kodu veya benzersiz numara (örn: P-0001)
            public string? UrunAdi { get; set; }       // ürün adı (örn: Tül54)
            public string? Renk { get; set; }          // varyant (örn: Krem, Beyaz)
            public decimal AlisFiyati { get; set; }    // satın alma fiyatı
            public decimal BirimFiyat { get; set; }    // satış fiyatı
        }

        // ---------- Kalıcılık ----------
        private static readonly string FilePath =
            Path.Combine(FileSystem.AppDataDirectory, "product_catalog.json");

        private static bool _loaded;
        private static readonly SemaphoreSlim _ioLock = new(1, 1);

        /// <summary>
        /// Uygulama içindeki paylaşılan ürün listesi.
        /// İlk açılışta demo veriler var; EnsureLoadedAsync çağrılınca JSON’dan yüklenir.
        /// </summary>
        public static ObservableCollection<ProductItem> Items { get; } =
            new ObservableCollection<ProductItem>
            {
                new ProductItem { UrunNo="TUL54-KREM",  UrunAdi="Tül54",   Renk="Krem",     AlisFiyati=28m, BirimFiyat=35m },
                new ProductItem { UrunNo="TUL54-BEYAZ", UrunAdi="Tül54",   Renk="Beyaz",    AlisFiyati=28m, BirimFiyat=35m },
                new ProductItem { UrunNo="PRD32-GRI",   UrunAdi="Perde32", Renk="Gri",      AlisFiyati=42m, BirimFiyat=52.5m },
                new ProductItem { UrunNo="JAL-ANT",     UrunAdi="Jaluzi",  Renk="Antrasit", AlisFiyati=95m, BirimFiyat=120m },
                new ProductItem { UrunNo="SINEK-SIYAH", UrunAdi="Sineklik",Renk="Siyah",    AlisFiyati=70m, BirimFiyat=85m },
            };

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        /// <summary>
        /// JSON’dan yükle (yalnızca bir kez). Dosya yoksa mevcut (seed) veri kalır.
        /// </summary>
        public static async Task EnsureLoadedAsync()
        {
            if (_loaded) return;

            await _ioLock.WaitAsync().ConfigureAwait(false);
            try
            {
                if (_loaded) return; // ikinci kez giren için
                if (File.Exists(FilePath))
                {
                    using var s = File.OpenRead(FilePath);
                    var list = await JsonSerializer.DeserializeAsync<List<ProductItem>>(s, _jsonOptions)
                               ?? new List<ProductItem>();
                    if (list.Count > 0)
                    {
                        Items.Clear();
                        foreach (var it in list)
                        {
                            Normalize(it);
                            Items.Add(it);
                        }
                    }
                }
            }
            catch
            {
                // dosya bozuksa sessiz geç; seed veri ile devam
            }
            finally
            {
                _loaded = true;
                _ioLock.Release();
            }
        }

        /// <summary>Geçerli listeyi JSON’a kaydet (atomik yazım).</summary>
        public static async Task SaveAsync()
        {
            await _ioLock.WaitAsync().ConfigureAwait(false);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                var list = Items.ToList();
                foreach (var it in list) Normalize(it);

                var tmp = FilePath + ".tmp";
                var json = JsonSerializer.Serialize(list, _jsonOptions);
                await File.WriteAllTextAsync(tmp, json).ConfigureAwait(false);

                // Atomik replace
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch
            {
                // isteğe bağlı: log
            }
            finally
            {
                _ioLock.Release();
            }
        }

        // ---------- Otomatik Ürün No ----------
        private static readonly Regex _autoNoRegex = new(@"^P-(\d+)$", RegexOptions.Compiled);

        /// <summary>
        /// Mevcut listedeki P-#### biçimindeki ürün numaralarını tarar ve bir sonrakini üretir.
        /// Hiç yoksa P-0001 ile başlar.
        /// </summary>
        public static string GetNextProductNo()
        {
            int max = 0;
            foreach (var s in Items.Select(i => i.UrunNo).Where(s => !string.IsNullOrWhiteSpace(s)))
            {
                var m = _autoNoRegex.Match(s!);
                if (m.Success && int.TryParse(m.Groups[1].Value, out int n) && n > max)
                    max = n;
            }
            return $"P-{(max + 1):0000}";
        }

        // ---------- Yardımcılar ----------
        private static void Normalize(ProductItem it)
        {
            it.UrunNo = (it.UrunNo ?? string.Empty).Trim();
            it.UrunAdi = (it.UrunAdi ?? string.Empty).Trim();
            it.Renk = (it.Renk ?? string.Empty).Trim();
            it.AlisFiyati = Math.Round(it.AlisFiyati, 2);
            it.BirimFiyat = Math.Round(it.BirimFiyat, 2);
        }
    }
}
