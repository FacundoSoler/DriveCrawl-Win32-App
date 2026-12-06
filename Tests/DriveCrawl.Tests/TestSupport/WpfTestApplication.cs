using System.Windows;

namespace DriveCrawl.Tests.TestSupport;

public static class WpfTestApplication
{
    // WPF tests run in parallel on separate STA threads, and only one Application may ever exist per process.
    private static readonly object CreationLock = new();

    /// <summary>
    /// At runtime App.xaml provides ModernWpf's theme resources; windows that call ThemeManager fail without them.
    /// </summary>
    public static void EnsureCreated()
    {
        lock (CreationLock)
        {
            if (Application.Current is not null)
                return;

            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Resources.MergedDictionaries.Add(new ModernWpf.ThemeResources());
            app.Resources.MergedDictionaries.Add(new ModernWpf.Controls.XamlControlsResources());
        }
    }
}
