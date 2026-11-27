using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Microsoft.Win32;

namespace Evirdiar;

internal sealed class MainWindow : Window
{
    private readonly Rclone engine = new();
    private readonly List<Profile> profiles;
    private readonly Dictionary<string, DateTimeOffset> retry = new();
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(2) };
    private readonly ComboBox remote = new() { MinWidth = 220 };
    private readonly ComboBox letter = new() { ItemsSource = Enumerable.Range('D', 23).Select(c => $"{(char)c}:").ToArray(), SelectedIndex = 0 };
    private readonly TextBox proxy = new() { Watermark = "http://proxy.example:8080" };
    private readonly CheckBox readOnly = new() { Content = Text.Translate("Read only") };
    private readonly CheckBox automatic = new() { Content = Text.Translate("Reconnect automatically") };
    private readonly CheckBox networkDrive = new() { Content = Text.Translate("Network drive"), IsChecked = true };
    private readonly TextBox volumeLabel = new() { Watermark = Text.Translate("Drive label (optional)"), MaxLength = 32 };
    private readonly StackPanel rows = new() { Spacing = 8 };
    private readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock editorStatus = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock emptyDrives = new() { Text = Text.Translate("No drives yet") };
    private readonly TextBlock remoteHint = new() { TextWrapping = TextWrapping.Wrap };
    private readonly Button saveDrive;
    private readonly StackPanel editorForm;
    private Window? editor;
    private bool configuring;
    private bool initialized;
    private Profile? editing;

    public MainWindow()
    {
        Title = "evirdiar";
        Width = 800;
        Height = 570;
        MinWidth = 600;
        MinHeight = 450;
        try { profiles = engine.Load(); }
        catch (Exception ex)
        {
            profiles = [];
            status.Text = ex.Message;
        }

        var heading = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 14,
            Children =
            {
                Logo(),
                new TextBlock { Text = "evirdiar", FontSize = 30, FontWeight = FontWeight.SemiBold,
                    VerticalAlignment = VerticalAlignment.Center }
            }
        };
        AutomationProperties.SetName(remote, Text.Translate("Storage"));
        AutomationProperties.SetName(letter, Text.Translate("Drive letter"));
        saveDrive = Action("Save drive", () => Run(SaveDrive));
        saveDrive.IsEnabled = false;
        remote.SelectionChanged += (_, _) => saveDrive.IsEnabled = remote.SelectedItem is string;
        editorForm = new StackPanel
        {
            Margin = new Thickness(24),
            Spacing = 10,
            Children =
            {
                new TextBlock { Text = Text.Translate("Storage") },
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8,
                    Children = { remote, Action("Configure storage", async () =>
                    {
                        if (configuring) return;
                        configuring = true;
                        try { await engine.ConfigureAsync(); await RefreshRemotes(); }
                        finally { configuring = false; }
                    }) } },
                remoteHint,
                new TextBlock { Text = Text.Translate("Drive letter") },
                letter,
                new TextBlock { Text = Evirdiar.Text.Translate("Proxy URL (optional)") }, proxy,
                volumeLabel,
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Children = { readOnly, automatic, networkDrive } },
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8,
                    Children = { saveDrive,
                        Action("Cancel", () => Run(() => editor?.Close())) } },
                editorStatus
            }
        };
        var logon = new CheckBox { Content = Text.Translate("Start at sign-in"), IsChecked = ReadStartup() };
        logon.IsCheckedChanged += (_, _) =>
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
                if (logon.IsChecked == true) key.SetValue("evirdiar", $"\"{Environment.ProcessPath}\"");
                else key.DeleteValue("evirdiar", false);
            }
            catch (Exception ex) { status.Text = ex.Message; }
        };
        Content = new ScrollViewer
        {
            Content = new StackPanel
            {
                Margin = new Thickness(28), Spacing = 18,
                Children = { heading, Action("Add a drive", () => OpenEditorAsync(null)), new Separator(),
                    new TextBlock { Text = Evirdiar.Text.Translate("Drives"), FontSize = 19,
                    FontWeight = FontWeight.SemiBold }, emptyDrives, rows, logon, status }
            }
        };
        foreach (var item in profiles.Where(p => p.Automatic)) retry[item.Drive] = DateTimeOffset.MinValue;
        RenderRows();
        Opened += async (_, _) =>
        {
            if (initialized) return;
            initialized = true;
            try { await RefreshRemotes(); } catch (Exception ex) { status.Text = ex.Message; }
            timer.Start();
        };
        timer.Tick += (_, _) => RefreshMounts();
        Closed += (_, _) => { timer.Stop(); engine.Dispose(); };
    }

    private static Control Logo()
    {
        var grid = new Grid { Width = 36, Height = 36, ColumnDefinitions = new("*,*"), RowDefinitions = new("*,*") };
        var colors = new[] { "#FF9B55", "#FB733D", "#F25931", "#D8462D" };
        for (var i = 0; i < colors.Length; i++)
        {
            var tile = new Border { Background = Brush.Parse(colors[i]), Margin = new Thickness(1), CornerRadius = new CornerRadius(2) };
            Grid.SetRow(tile, i / 2);
            Grid.SetColumn(tile, i % 2);
            grid.Children.Add(tile);
        }
        return grid;
    }

    private static bool ReadStartup()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
        return key?.GetValue("evirdiar") is string;
    }

    private Button Action(string label, Func<Task> action)
    {
        var button = new Button { Content = Text.Translate(label) };
        button.Click += async (_, _) =>
        {
            button.IsEnabled = false;
            try { await action(); }
            catch (Exception ex) { (editor is null ? status : editorStatus).Text = ex.Message; }
            finally { button.IsEnabled = true; }
        };
        return button;
    }

    private static Task Run(Action action)
    {
        action();
        return Task.CompletedTask;
    }

    private async Task RefreshRemotes()
    {
        var selected = remote.SelectedItem as string ?? editing?.Remote;
        var remotes = await engine.ListRemotesAsync();
        remote.ItemsSource = remotes;
        remoteHint.Text = remotes.Length == 0 ? Text.Translate("Configure storage to add your first connection.") : null;
        remote.SelectedIndex = selected is not null ? Array.IndexOf(remotes, selected) :
            remotes.Length > 0 ? 0 : -1;
    }

    private async Task OpenEditorAsync(Profile? item)
    {
        ResetForm();
        if (item is not null) BeginEdit(item);
        editorStatus.Text = null;
        remoteHint.Text = remote.ItemCount == 0 ? Text.Translate("Configure storage to add your first connection.") : null;
        var dialog = new Window
        {
            Title = item is null ? Text.Translate("Add a drive") : $"{Text.Translate("Edit drive")} {item.Drive}",
            Width = 570,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
            Content = editorForm
        };
        editor = dialog;
        try { await dialog.ShowDialog(this); }
        finally
        {
            dialog.Content = null;
            editor = null;
            editing = null;
        }
    }

    private void BeginEdit(Profile item)
    {
        editing = item;
        remote.SelectedItem = item.Remote;
        letter.SelectedItem = item.Drive;
        proxy.Text = item.Proxy;
        volumeLabel.Text = item.VolumeLabel;
        readOnly.IsChecked = item.ReadOnly;
        automatic.IsChecked = item.Automatic;
        networkDrive.IsChecked = item.NetworkDrive;
    }

    private void ResetForm()
    {
        editing = null;
        remote.SelectedIndex = remote.ItemCount > 0 ? 0 : -1;
        letter.SelectedIndex = 0;
        proxy.Text = null;
        volumeLabel.Text = null;
        readOnly.IsChecked = false;
        automatic.IsChecked = false;
        networkDrive.IsChecked = true;
    }

    private void SaveDrive()
    {
        var label = volumeLabel.Text?.Trim();
        var profile = new Profile((string?)remote.SelectedItem ?? "", (string?)letter.SelectedItem ?? "",
            proxy.Text?.Trim() ?? "", readOnly.IsChecked == true, automatic.IsChecked == true,
            networkDrive.IsChecked == true, string.IsNullOrEmpty(label) ? null : label);
        Rclone.Validate(profile);
        if (profiles.Any(p => p != editing && p.Drive == profile.Drive))
            throw new InvalidOperationException("This drive letter already has a profile.");
        if (editing is { } previous)
        {
            if (engine.Running(previous.Drive))
                throw new InvalidOperationException("Disconnect the drive before saving changes.");
            Replace(profiles.Select(p => p == previous ? profile : p).ToList());
            retry.Remove(previous.Drive);
        }
        else
            Replace([.. profiles, profile]);
        if (profile.Automatic) retry[profile.Drive] = DateTimeOffset.MinValue;
        editor?.Close();
    }

    private void Replace(List<Profile> updated)
    {
        engine.Save(updated);
        profiles.Clear();
        profiles.AddRange(updated);
        RenderRows();
    }

    private void RefreshMounts()
    {
        foreach (var profile in profiles)
        {
            if (engine.Running(profile.Drive) || !retry.TryGetValue(profile.Drive, out var due) || due > DateTimeOffset.UtcNow)
                continue;
            retry[profile.Drive] = DateTimeOffset.UtcNow.AddSeconds(30);
            try { engine.Mount(profile); }
            catch (Exception ex) { status.Text = $"{profile.Drive} {ex.Message}"; }
        }
        RefreshDriveRows();
    }

    private void RefreshDriveRows()
    {
        var drives = Environment.GetLogicalDrives();
        foreach (var row in rows.Children.OfType<StackPanel>())
        {
            var profile = (Profile)row.Tag!;
            var running = engine.Running(profile.Drive);
            var mounted = running && drives.Contains(profile.Drive + @"\", StringComparer.OrdinalIgnoreCase);
            ((TextBlock)row.Children[1]).Text = Text.Translate(mounted ? "Mounted" : running ? "Connecting" : "Disconnected");
            ((Button)row.Children[2]).Content = Text.Translate(running ? "Disconnect" : "Connect");
            ((Button)row.Children[3]).IsEnabled = mounted;
        }
    }

    private void RenderRows()
    {
        rows.Children.Clear();
        emptyDrives.IsVisible = profiles.Count == 0;
        foreach (var item in profiles)
        {
            rows.Children.Add(new StackPanel
            {
                Tag = item, Orientation = Orientation.Horizontal, Spacing = 10,
                Children =
                {
                    new TextBlock { Text = $"{item.Drive}  {item.VolumeLabel ?? item.Remote}", Width = 155, TextTrimming = TextTrimming.CharacterEllipsis,
                        VerticalAlignment = VerticalAlignment.Center },
                    new TextBlock { Width = 105, VerticalAlignment = VerticalAlignment.Center },
                    Action("Connect", () => Run(() =>
                    {
                        if (engine.Running(item.Drive))
                        {
                            retry.Remove(item.Drive);
                            engine.Stop(item.Drive);
                        }
                        else
                        {
                            engine.Mount(item);
                            if (item.Automatic) retry[item.Drive] = DateTimeOffset.UtcNow.AddSeconds(30);
                        }
                        RefreshDriveRows();
                    })),
                    Action("Open", () => Run(() =>
                        Process.Start(new ProcessStartInfo(item.Drive + @"\") { UseShellExecute = true }))),
                    Action("Edit", () => OpenEditorAsync(item)),
                    Action("Remove profile", () => Run(() =>
                    {
                        retry.Remove(item.Drive);
                        engine.Stop(item.Drive);
                        Replace(profiles.Where(p => p != item).ToList());
                        if (editing == item) ResetForm();
                    }))
                }
            });
        }
        RefreshDriveRows();
    }
}
