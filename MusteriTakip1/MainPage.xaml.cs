// Path: MainPage.xaml.cs
namespace MusteriTakip1
{
    public partial class MainPage : ContentPage
    {
        int count;  // varsayılan olarak 0

        public MainPage()
        {
            InitializeComponent();
        }

        private void OnCounterClicked(object sender, EventArgs e)
        {
            count++;

            if (count == 1)
                CounterBtn.Text = $"Clicked {count} time";
            else
                CounterBtn.Text = $"Clicked {count} times";

            SemanticScreenReader.Announce(CounterBtn.Text);
        }
    }
}
