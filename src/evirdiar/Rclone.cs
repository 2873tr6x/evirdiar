using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Evirdiar;

internal sealed record Profile(string Remote, string Drive, string Proxy, bool ReadOnly, bool Automatic,
    bool NetworkDrive = false, string? VolumeLabel = null);

internal sealed class Rclone : IDisposable
{
    private readonly Dictionary<string, Process> mounts = new(StringComparer.OrdinalIgnoreCase);
    public string DirectoryPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "evirdiar");
    private string Executable => Path.Combine(AppContext.BaseDirectory, "rclone", "rclone.exe");
    private string Settings => Path.Combine(DirectoryPath, "profiles.json");

    public Rclone() => Directory.CreateDirectory(DirectoryPath);

    public List<Profile> Load() => File.Exists(Settings)
        ? JsonSerializer.Deserialize<List<Profile>>(File.ReadAllText(Settings)) ?? []
        : [];

    public void Save(List<Profile> profiles)
    {
        var temporary = Settings + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(profiles));
        File.Move(temporary, Settings, overwrite: true);
    }

    public static void Validate(Profile profile)
    {
        if (profile.VolumeLabel is { } label && (label.Length > 32 || label.Any(char.IsControl)))
            throw new ArgumentException("The drive label must be at most 32 characters and contain no control characters.");
        if (!Regex.IsMatch(profile.Remote, @"\A[\p{L}\p{N}_ .-]+\z") || string.IsNullOrWhiteSpace(profile.Remote)
            || !Regex.IsMatch(profile.Drive, @"\A[D-Z]:\z"))
            throw new ArgumentException("Select a configured remote and a drive letter from D: to Z:.");
        if (profile.Proxy.Length > 0 &&
            (!Uri.TryCreate(profile.Proxy, UriKind.Absolute, out var proxy) ||
             proxy.Scheme is not ("http" or "https" or "socks5" or "socks5h") ||
             string.IsNullOrEmpty(proxy.Host) || proxy.Port < 1 ||
             proxy.UserInfo.Length > 0 || proxy.AbsolutePath is not ("" or "/") ||
             proxy.Query.Length > 0 || proxy.Fragment.Length > 0))
            throw new ArgumentException("Enter an HTTP or SOCKS5 proxy URL with a port and without credentials.");
    }

    private ProcessStartInfo Command(bool console, params string[] args)
    {
        if (!File.Exists(Executable))
            throw new InvalidOperationException(Text.Translate("rclone is missing. Reinstall evirdiar."));
        var command = new ProcessStartInfo(Executable)
        {
            CreateNoWindow = !console,
            UseShellExecute = console
        };
        command.ArgumentList.Add("--config");
        command.ArgumentList.Add(Path.Combine(DirectoryPath, "rclone.conf"));
        foreach (var arg in args)
            command.ArgumentList.Add(arg);
        return command;
    }

    public async Task ConfigureAsync()
    {
        using var process = Process.Start(Command(true, "config"))!;
        await process.WaitForExitAsync();
    }

    public async Task<string[]> ListRemotesAsync()
    {
        var command = Command(false, "listremotes");
        command.RedirectStandardOutput = true;
        command.RedirectStandardError = true;
        using var process = Process.Start(command)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        try { await process.WaitForExitAsync(timeout.Token); }
        catch (OperationCanceledException)
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            throw new TimeoutException("rclone did not list remotes within 15 seconds.");
        }
        if (process.ExitCode != 0) throw new InvalidOperationException((await error).Trim());
        return (await output).Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(line => line.EndsWith(':')).Select(line => line[..^1]).ToArray();
    }

    public bool Running(string drive)
    {
        if (!mounts.TryGetValue(drive, out var process)) return false;
        if (!process.HasExited) return true;
        mounts.Remove(drive);
        process.Dispose();
        return false;
    }

    public void Mount(Profile profile)
    {
        Validate(profile);
        if (Running(profile.Drive)) return;
        if (Environment.GetLogicalDrives().Contains(profile.Drive + @"\", StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("This drive letter is already in use.");
        var command = Command(false, "mount", profile.Remote + ":", profile.Drive,
            "--vfs-cache-mode", profile.ReadOnly ? "off" : "writes",
            "--cache-dir", Path.Combine(DirectoryPath, "cache"),
            "--log-file", Path.Combine(DirectoryPath, $"mount-{profile.Drive[0]}.log"));
        if (profile.ReadOnly) command.ArgumentList.Add("--read-only");
        if (profile.NetworkDrive) command.ArgumentList.Add("--network-mode");
        if (!string.IsNullOrEmpty(profile.VolumeLabel))
        {
            command.ArgumentList.Add("--volname");
            command.ArgumentList.Add(profile.VolumeLabel);
        }
        foreach (var variable in new[] { "HTTP_PROXY", "HTTPS_PROXY", "ALL_PROXY", "NO_PROXY" })
            command.Environment.Remove(variable);
        if (profile.Proxy.Length > 0)
        {
            command.Environment["HTTP_PROXY"] = profile.Proxy;
            command.Environment["HTTPS_PROXY"] = profile.Proxy;
        }
        mounts.Add(profile.Drive, Process.Start(command)!);
    }

    public void Stop(string drive)
    {
        if (!mounts.TryGetValue(drive, out var process)) return;
        if (!process.HasExited)
        {
            process.Kill(entireProcessTree: true);
            if (!process.WaitForExit(5000)) throw new TimeoutException("The mount is still stopping.");
        }
        mounts.Remove(drive);
        process.Dispose();
    }

    public void Dispose()
    {
        foreach (var drive in mounts.Keys.ToArray())
            Stop(drive);
    }
}
