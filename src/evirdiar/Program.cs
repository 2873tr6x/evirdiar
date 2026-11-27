using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform;
using Avalonia.Themes.Fluent;

namespace Evirdiar;

internal sealed class App : Application
{
    [STAThread]
    public static void Main(string[] args)
    {
        using var instance = new Mutex(true, @"Local\evirdiar.desktop", out var first);
        if (first)
            AppBuilder.Configure<App>().UsePlatformDetect().StartWithClassicDesktopLifetime(args);
    }

    public override void Initialize() => Styles.Add(new FluentTheme());

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var window = new MainWindow();
            desktop.MainWindow = window;
            ConfigureTray(desktop, window);
        }
        base.OnFrameworkInitializationCompleted();
    }

    private void ConfigureTray(IClassicDesktopStyleApplicationLifetime desktop, Window window)
    {
        using var image = AssetLoader.Open(new Uri("avares://evirdiar/Assets/tray.png"));
        var icon = new WindowIcon(image);
        window.Icon = icon;

        void ShowWindow()
        {
            if (!window.IsVisible) window.Show();
            if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
            window.Activate();
        }

        var open = new NativeMenuItem(Text.Translate("Open evirdiar"));
        open.Click += (_, _) => ShowWindow();
        var exit = new NativeMenuItem(Text.Translate("Exit"));
        exit.Click += (_, _) => desktop.Shutdown();
        var menu = new NativeMenu();
        menu.Add(open);
        menu.Add(exit);
        var tray = new TrayIcon { Icon = icon, ToolTipText = "evirdiar", Menu = menu, IsVisible = true };
        tray.Clicked += (_, _) => ShowWindow();
        TrayIcon.SetIcons(this, new TrayIcons { tray });

        window.Closing += (_, args) =>
        {
            if (args.CloseReason != WindowCloseReason.WindowClosing || args.IsProgrammatic) return;
            args.Cancel = true;
            window.Hide();
        };
        desktop.Exit += (_, _) => tray.Dispose();
    }
}
