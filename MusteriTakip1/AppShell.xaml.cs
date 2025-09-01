// Path: MusteriTakip1/AppShell.xaml.cs
namespace MusteriTakip1;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // Shell route kayıtları (GoToAsync(nameof(...)) ile uyumlu)
        Routing.RegisterRoute(nameof(Pages.OrderFormPage), typeof(Pages.OrderFormPage));
        Routing.RegisterRoute(nameof(Pages.OrdersPage), typeof(Pages.OrdersPage));
        Routing.RegisterRoute(nameof(Pages.NewCustomerPage), typeof(Pages.NewCustomerPage));
        Routing.RegisterRoute(nameof(Pages.OrderDetailPage), typeof(Pages.OrderDetailPage));
        Routing.RegisterRoute(nameof(Pages.StockPage), typeof(Pages.StockPage));
        Routing.RegisterRoute(nameof(Pages.DashboardPage), typeof(Pages.DashboardPage));
        Routing.RegisterRoute(nameof(Pages.DiagnosticsPage), typeof(Pages.DiagnosticsPage));
        Routing.RegisterRoute(nameof(Pages.FinanceReportPage), typeof(Pages.FinanceReportPage));
        Routing.RegisterRoute(nameof(Pages.UrunKataloguPage), typeof(Pages.UrunKataloguPage));
    }
}
