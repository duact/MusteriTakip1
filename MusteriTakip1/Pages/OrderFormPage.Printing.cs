using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using System;
using System.Collections.Generic;                   // <<< List<>
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using MusteriTakip1.Models;                         // <<< OrderSnapshot, OrderLineSnapshot

#if WINDOWS
using WinWebView2 = Microsoft.UI.Xaml.Controls.WebView2;
using WinCore = Microsoft.Web.WebView2.Core;
#endif

namespace MusteriTakip1.Pages
{
    public partial class OrderFormPage : ContentPage
    {
        private static async Task<string> CreateMeasureIcsAsync(OrderSnapshot order)
        {
            DateTime dtStart = (order.MeasurementDate ?? DateTime.Today).Date;
            DateTime dtEnd = dtStart.AddHours(1);

            static string ToUtc(DateTime d) => d.ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'");
            static string Esc(string? s) =>
                (s ?? "").Replace(@"\\", @"\\").Replace(";", @"\;").Replace(",", @"\,").Replace("\n", @"\n");

            var sb = new StringBuilder();
            sb.AppendLine("BEGIN:VCALENDAR");
            sb.AppendLine("VERSION:2.0");
            sb.AppendLine("PRODID:-//MusteriTakip1//TR");
            sb.AppendLine("BEGIN:VEVENT");
            sb.AppendLine($"UID:{order.OrderNo}@musteritakip1");
            sb.AppendLine($"DTSTAMP:{ToUtc(DateTime.UtcNow)}");
            sb.AppendLine($"DTSTART:{ToUtc(dtStart)}");
            sb.AppendLine($"DTEND:{ToUtc(dtEnd)}");
            sb.AppendLine($"SUMMARY:Ölçü Randevusu — {Esc(order.CustomerName)}");
            sb.AppendLine($"LOCATION:{Esc(order.CustomerAddress)}");
            sb.AppendLine($"DESCRIPTION:Sipariş #{order.OrderNo}\\nToplam: {order.GrandTotal:0.##}");
            sb.AppendLine("END:VEVENT");
            sb.AppendLine("END:VCALENDAR");

            var path = System.IO.Path.Combine(FileSystem.CacheDirectory, $"{order.OrderNo}_measure.ics");
            await System.IO.File.WriteAllTextAsync(path, sb.ToString());
            return path;
        }

        private static string SvgCurtainSingle() => @"<svg viewBox='0 0 200 120' xmlns='http://www.w3.org/2000/svg'>
  <rect x='10' y='18' width='180' height='6' fill='#000'/>
  <rect x='12' y='24' width='4' height='10' fill='#000'/>
  <rect x='184' y='24' width='4' height='10' fill='#000'/>
  <rect x='20' y='34' width='160' height='72' fill='none' stroke='#000' stroke-width='2'/>
  <g stroke='#000' stroke-width='1'>
    <line x1='30' y1='34' x2='30' y2='106'/>
    <line x1='40' y1='34' x2='40' y2='106'/>
    <line x1='50' y1='34' x2='50' y2='106'/>
    <line x1='60' y1='34' x2='60' y2='106'/>
    <line x1='70' y1='34' x2='70' y2='106'/>
    <line x1='80' y1='34' x2='80' y2='106'/>
    <line x1='90' y1='34' x2='90' y2='106'/>
    <line x1='100' y1='34' x2='100' y2='106'/>
    <line x1='110' y1='34' x2='110' y2='106'/>
    <line x1='120' y1='34' x2='120' y2='106'/>
    <line x1='130' y1='34' x2='130' y2='106'/>
    <line x1='140' y1='34' x2='140' y2='106'/>
    <line x1='150' y1='34' x2='150' y2='106'/>
    <line x1='160' y1='34' x2='160' y2='106'/>
    <line x1='170' y1='34' x2='170' y2='106'/>
  </g>
</svg>";

        private static string SvgCurtainDouble() => @"<svg viewBox='0 0 200 120' xmlns='http://www.w3.org/2000/svg'>
  <rect x='10' y='18' width='180' height='6' fill='#000'/>
  <rect x='12' y='24' width='4' height='10' fill='#000'/>
  <rect x='184' y='24' width='4' height='10' fill='#000'/>
  <path d='M20,34 L95,34 L70,106 L20,106 Z' fill='none' stroke='#000' stroke-width='2'/>
  <path d='M180,34 L105,34 L130,106 L180,106 Z' fill='none' stroke='#000' stroke-width='2'/>
  <line x1='63' y1='80' x2='63' y2='106' stroke='#000' stroke-width='1'/>
  <line x1='137' y1='80' x2='137' y2='106' stroke='#000' stroke-width='1'/>
</svg>";

        // Yazı tabanlı MONDIAL / STOFFEN logo (base64 SVG)
        private static string Base64MondialLogo()
        {
            const string svg = @"
<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 380 70'>
  <style>
    .t1{font:700 44px Arial, Helvetica, sans-serif; letter-spacing:2px;}
    .t2{font:700 28px Arial, Helvetica, sans-serif; letter-spacing:3px;}
  </style>
  <text x='8' y='45' class='t1'>MONDIAL</text>
  <text x='12' y='67' class='t2'>STOFFEN</text>
</svg>";
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(svg));
        }

        private static bool IsCurtain(OrderLineSnapshot ln)
        {
            var idx = IndexFromAny(ProductsData, ln.Product);
            return idx == 0 || idx == 1; // Tül Perde veya Perde
        }

        private static bool IsSinglePanel(string? appearance)
            => IndexFromAny(AppearanceData, appearance) == 0;

        private static async Task<string> CreateBonsHtmlAsync(OrderSnapshot order)
        {
            var items = (order.Lines ?? new List<OrderLineSnapshot>()).Where(IsCurtain).ToList();
            if (items.Count == 0) items.Add(new OrderLineSnapshot());

            string H(string? s) => WebUtility.HtmlEncode(s ?? "");

            string b64Single = Convert.ToBase64String(Encoding.UTF8.GetBytes(SvgCurtainSingle()));
            string b64Double = Convert.ToBase64String(Encoding.UTF8.GetBytes(SvgCurtainDouble()));
            string b64Logo = Base64MondialLogo();

            var sb = new StringBuilder();
            sb.AppendLine("<!doctype html><html><head><meta charset='utf-8'><title>Bonlar</title>");
            sb.AppendLine(@"
<style>
  /* Tam sayfa, sıfır kenar boşluğu */
  @page { size: A4 landscape; margin: 0; }
  html, body { height:100%; margin:0; }
  body { font-family: Arial, Helvetica, sans-serif; color:#000; margin:0; }

  /* 3×2 grid, kartlar arasında SIFIR boşluk */
  .page{
    width:297mm; height:210mm;
    display:grid;
    grid-template-columns:repeat(3,1fr);
    grid-template-rows:repeat(2,1fr);
    gap:0; padding:0; margin:0; box-sizing:border-box;
    page-break-after:always;
  }

  /* Kart hücreyi TAM doldursun; kenarlarda boşluk olmasın */
  .card{
    width:100%; height:100%;
    border:1.2px solid #000; border-radius:0;
    padding:4mm; margin:0; box-sizing:border-box;
    display:flex; flex-direction:column;
  }

  .head{ display:flex; justify-content:space-between; align-items:center; margin:0 0 3mm 0; font-size:11px; }
  .logo{ display:flex; align-items:center; gap:6px; }
  /* Logo daha küçük */
  .logoimg{ height:10mm; width:auto; display:block; }

  .formno{ font-weight:700; }
  .title{ font-weight:bold; font-size:14px; margin:0 0 2mm 0; }
  .row{ display:grid; grid-template-columns:30mm 1fr; gap:2mm; font-size:11px; }
  .imgbox{
    position:relative; border:1.2px solid #000; border-radius:4px;
    margin-top:3mm; height:48mm; display:flex; align-items:center; justify-content:center;
    overflow:hidden; padding:0; box-sizing:border-box;
  }
  .imgarea{ flex:1; height:100%; display:flex; align-items:center; justify-content:center; }
  .cur{ max-width:100%; max-height:100%; display:block; }
  .wcap{ position:absolute; top:2mm; left:50%; transform:translateX(-50%); font-size:11px; white-space:nowrap; background:#fff; padding:0 1mm; font-weight:700; }
  .sideh{ height:100%; display:flex; align-items:center; justify-content:center; padding:0 1mm; }
  .hcap{ writing-mode:vertical-rl; text-orientation:mixed; font-size:11px; white-space:nowrap; font-weight:700; }
  .muted{ color:#333; }
</style>
</head><body>");

            int total = items.Count;
            int pages = (int)Math.Ceiling(total / 6.0);

            for (int p = 0; p < pages; p++)
            {
                sb.AppendLine("<div class='page'>");

                var slice = items.Skip(p * 6).Take(6).ToList();
                for (int i = 0; i < slice.Count; i++)
                {
                    var ln = slice[i];
                    int indexOnPage = i;

                    bool isSingle = IsSinglePanel(ln.Appearance);
                    string imgSrc = isSingle
                        ? $"data:image/svg+xml;base64,{b64Single}"
                        : $"data:image/svg+xml;base64,{b64Double}";

                    string productName = string.IsNullOrWhiteSpace(ln.ProductName) ? "-" : ln.ProductName!;
                    string color = string.IsNullOrWhiteSpace(ln.Color) ? "-" : ln.Color!;
                    string pile = string.IsNullOrWhiteSpace(ln.Pile) ? "-" : LocalizeFromAny(PilesData, ln.Pile!);
                    string qty = ln.Quantity > 0 ? ln.Quantity.ToString("0.##", CultureInfo.GetCultureInfo("tr-TR")) : "-";

                    var tr = CultureInfo.GetCultureInfo("tr-TR");
                    string w = ln.WidthCm > 0 ? ln.WidthCm.ToString("0.##", tr) : "-";

                    // Bon için ayarlanmış yükseklik (dalga -3.0, tek/çift/düz -1.5)
                    double adjHVal = ln.HeightCm;
                    if (adjHVal > 0)
                    {
                        int pileIdx = IndexFromAny(PilesData, ln.Pile);
                        double delta = 0.0;
                        if (pileIdx == 0) delta = 3.0;                    // Dalga
                        else if (pileIdx == 1 || pileIdx == 2 || pileIdx == 3) delta = 1.5; // Tek/Çift/Düz
                        adjHVal = Math.Max(0, adjHVal - delta);
                    }
                    string h = adjHVal > 0 ? adjHVal.ToString("0.##", tr) : "-";

                    int globalIndex = p * 6 + indexOnPage + 1;
                    string formNoText = order.WorkshopFormNo.HasValue && order.WorkshopFormNo.Value > 0
                        ? $"Form No: {order.WorkshopFormNo.Value} - {globalIndex}/{total}"
                        : $"Form No: — - {globalIndex}/{total}";

                    sb.AppendLine("<div class='card'>");
                    sb.AppendLine("<div class='head'>");
                    sb.AppendLine($"<div class='logo'><img class='logoimg' alt='MONDIAL STOFFEN' src='data:image/svg+xml;base64,{b64Logo}'/></div>");
                    sb.AppendLine($"<div class='formno'>{H(formNoText)}</div>");
                    sb.AppendLine("</div>");

                    sb.AppendLine("<div class='title'>Bon</div>");
                    sb.AppendLine("<div class='row'><div>Ürün adı</div><div>" + H(productName) + "</div></div>");
                    sb.AppendLine("<div class='row'><div>Renk</div><div>" + H(color) + "</div></div>");
                    sb.AppendLine("<div class='row'><div>Miktar (metre)</div><div>" + H(qty) + "</div></div>");
                    sb.AppendLine("<div class='row'><div>Pile</div><div>" + H(pile) + "</div></div>");

                    sb.AppendLine("<div class='imgbox'>");
                    sb.AppendLine($"<div class='wcap'>Genişlik: {H(w)} cm</div>");
                    sb.AppendLine("<div class='imgarea'>");
                    sb.AppendLine($"<img class='cur' alt='curtain' src='{imgSrc}'/>");
                    sb.AppendLine("</div>");
                    sb.AppendLine("<div class='sideh'><div class='hcap'>Yükseklik: " + H(h) + " cm</div></div>");
                    sb.AppendLine("</div>");

                    sb.AppendLine("</div>");
                }

                sb.AppendLine("</div>");
            }

            sb.AppendLine("<script>const pages=document.querySelectorAll('.page'); if(pages.length){ pages[pages.length-1].style.pageBreakAfter='auto'; }</script>");
            sb.AppendLine("</body></html>");

            var path = System.IO.Path.Combine(FileSystem.CacheDirectory, $"{order.OrderNo}_bonlar.html");
            await System.IO.File.WriteAllTextAsync(path, sb.ToString(), Encoding.UTF8);
            return path;
        }

        private static async Task<bool> TryCreatePdfFromHtmlAsync(string html, string outputPath)
        {
#if WINDOWS
            try
            {
                var wv = new WinWebView2();
                await wv.EnsureCoreWebView2Async();

                var tcs = new TaskCompletionSource<bool>();
                wv.NavigationCompleted += (s, e) => tcs.TrySetResult(true);

                wv.NavigateToString(html);
                await tcs.Task;

                var env = wv.CoreWebView2.Environment;
                var settings = env.CreatePrintSettings();
                settings.Orientation = WinCore.CoreWebView2PrintOrientation.Landscape;

                await wv.CoreWebView2.PrintToPdfAsync(outputPath, settings);
                return System.IO.File.Exists(outputPath);
            }
            catch
            {
                return false;
            }
#else
            await Task.CompletedTask;
            return false;
#endif
        }

        private static async Task<string> CreatePrintableHtmlAsync(OrderSnapshot order)
        {
            var nl = CultureInfo.GetCultureInfo("nl-NL");
            string H(string? s) => WebUtility.HtmlEncode(s ?? "");

            string stageTitle = string.IsNullOrWhiteSpace(order.Stage) ? "Sipariş" : order.Stage;
            // DÜZELTME: Math.max → Math.Max
            double vatRate = order.Subtotal > 0
                ? Math.Round(order.Vat / Math.Max(0.0001, order.Subtotal) * 100.0)
                : 0;

            var sb = new StringBuilder();
            sb.AppendLine("<!doctype html>");
            sb.AppendLine("<html><head><meta charset='utf-8'>");
            sb.AppendLine("<title>Sipariş Formu</title>");
            sb.AppendLine(@"<style>
                @page { size: A4 landscape; margin: 12mm; }
                body { font-family: Arial, Helvetica, sans-serif; color:#000; }
                h1 { margin:0 0 8px 0; font-size:22px; }
                h2 { margin:0 0 6px 0; font-size:16px; }
                .row { display:flex; justify-content:space-between; gap:16px; }
                .box { border:1px solid #ccc; border-radius:8px; padding:10px; }
                .muted { color:#555; }
                table { width:100%; border-collapse:collapse; margin-top:8px; }
                th,td { border:1px solid #ccc; padding:6px 8px; font-size:12px; vertical-align:top; }
                th { background:#f3f3f3; text-align:left; }
                .right { text-align:right; }
                .center { text-align:center; }
                .totals { width:45%; margin-left:auto; }
                .signature { height:70px; border:1px solid #bbb; border-radius:6px; }
                .small { font-size:12px; }
            </style>");
            sb.AppendLine("</head><body>");

            sb.AppendLine("<div class='row'>");
            sb.AppendLine("<div>");
            sb.AppendLine($"<h1>Sipariş Formu — {H(stageTitle)}</h1>");
            sb.AppendLine($"<div class='muted small'>Oluşturma: {DateTime.Now:dd.MM.yyyy HH:mm}</div>");
            sb.AppendLine("</div>");
            sb.AppendLine("<div style='text-align:right'>");
            if (order.WorkshopFormNo.HasValue && order.WorkshopFormNo.Value > 0)
                sb.AppendLine($"<div><b>Form No:</b> {order.WorkshopFormNo.Value}</div>");
            sb.AppendLine($"<div><b>Order No:</b> {H(order.OrderNo)}</div>");
            sb.AppendLine($"<div><b>Tarih:</b> {DateTime.Now:dd.MM.yyyy}</div>");
            sb.AppendLine("</div></div>");

            sb.AppendLine("<div class='row' style='margin-top:8px'>");
            sb.AppendLine("<div class='box' style='flex:1'>");
            sb.AppendLine("<h2>Müşteri</h2>");
            sb.AppendLine($"<div><b>Ad Soyad:</b> {H(order.CustomerName)}</div>");
            sb.AppendLine($"<div><b>Telefon:</b> {H(order.CustomerPhone)}</div>");
            sb.AppendLine($"<div><b>Adres:</b> {H(order.CustomerAddress)}</div>");
            sb.AppendLine("</div>");

            sb.AppendLine("<div class='box' style='width:35%'>");
            sb.AppendLine("<h2>Özet</h2>");
            if (order.MeasurementDate.HasValue)
                sb.AppendLine($"<div><b>Ölçü Tarihi:</b> {order.MeasurementDate:dd.MM.yyyy}</div>");
            var installDateProp = order.GetType().GetProperty("InstallDate");
            if (installDateProp != null)
            {
                var val = installDateProp.GetValue(order) as DateTime?;
                if (val.HasValue)
                    sb.AppendLine($"<div><b>Montaj Tarihi:</b> {val:dd.MM.yyyy}</div>");
            }
            sb.AppendLine("</div></div>");

            sb.AppendLine("<table>");
            sb.AppendLine("<thead><tr>");
            sb.AppendLine("<th class='center' style='width:36px'>#</th>");
            sb.AppendLine("<th>Oda</th><th>Cam</th><th>Ürün</th><th>Ürün Adı</th><th>Renk</th><th>Pile</th><th>Görünüş</th>");
            sb.AppendLine("<th class='right'>Genişlik</th><th class='right'>Yükseklik</th><th class='right'>Miktar</th><th class='right'>Birim</th><th class='right'>Tutar</th>");
            sb.AppendLine("</tr></thead><tbody>");

            int i = 1;
            foreach (var ln in order.Lines ?? new())
            {
                var appText = string.IsNullOrWhiteSpace(ln.Appearance) ? "-" : ln.Appearance;

                sb.AppendLine("<tr>");
                sb.AppendLine($"<td class='center'>{i++}</td>");
                sb.AppendLine($"<td>{H(ln.Room)}</td>");
                sb.AppendLine($"<td>{H(ln.Window)}</td>");
                sb.AppendLine($"<td>{H(ln.Product)}</td>");
                sb.AppendLine($"<td>{H(ln.ProductName)}</td>");
                sb.AppendLine($"<td>{H(ln.Color)}</td>");
                sb.AppendLine($"<td>{H(ln.Pile)}</td>");
                sb.AppendLine($"<td>{H(appText)}</td>");
                sb.AppendLine($"<td class='right'>{ln.WidthCm:0.##}</td>");
                sb.AppendLine($"<td class='right'>{ln.HeightCm:0.##}</td>");
                sb.AppendLine($"<td class='right'>{ln.Quantity:0.##}</td>");
                sb.AppendLine($"<td class='right'>{ln.UnitPrice.ToString("C", nl)}</td>");
                sb.AppendLine($"<td class='right'>{ln.Amount.ToString("C", nl)}</td>");
                sb.AppendLine("</tr>");
            }

            if (!string.IsNullOrWhiteSpace(order.InstallationChoice) && order.InstallationAmount > 0)
            {
                sb.AppendLine("<tr>");
                sb.AppendLine("<td class='center'>-</td><td colspan='10'><i>Kurulum</i>: " + H(order.InstallationChoice) + "</td>");
                sb.AppendLine("<td class='right'>-</td>");
                sb.AppendLine($"<td class='right'>{order.InstallationAmount.ToString("C", nl)}</td>");
                sb.AppendLine("</tr>");
            }

            sb.AppendLine("</tbody></table>");

            sb.AppendLine("<table class='totals' style='margin-top:10px'>");
            sb.AppendLine("<tbody>");
            sb.AppendLine($"<tr><td><b>Ara Toplam</b></td><td class='right'>{order.Subtotal.ToString("C", nl)}</td></tr>");
            sb.AppendLine($"<tr><td><b>BTW ({vatRate:0}%)</b></td><td class='right'>{order.Vat.ToString("C", nl)}</td></tr>");
            sb.AppendLine($"<tr><td><b>Genel Toplam</b></td><td class='right'><b>{order.GrandTotal.ToString("C", nl)}</b></td></tr>");
            sb.AppendLine($"<tr><td>Ön Ödeme</td><td class='right'>{order.Prepayment.ToString("C", nl)}</td></tr>");
            double remaining = Math.Max(0, order.GrandTotal - order.Prepayment);
            sb.AppendLine($"<tr><td><b>Kalan Ödeme</b></td><td class='right'><b>{remaining.ToString("C", nl)}</b></td></tr>");
            sb.AppendLine("</tbody></table>");

            sb.AppendLine("<div class='row' style='margin-top:18px'>");
            sb.AppendLine("<div style='flex:1'><div class='muted small'>Müşteri</div><div class='signature'></div></div>");
            sb.AppendLine("<div style='flex:1'><div class='muted small'>Firma</div><div class='signature'></div></div>");
            sb.AppendLine("</div>");

            sb.AppendLine("</body></html>");

            var path = System.IO.Path.Combine(FileSystem.CacheDirectory, $"{order.OrderNo}_form.html");
            await System.IO.File.WriteAllTextAsync(path, sb.ToString(), Encoding.UTF8);
            return path;
        }
    }
}
