using BookReaderApp.Views;

namespace BookReaderApp;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute(nameof(ReaderPage), typeof(ReaderPage));
    }
}
