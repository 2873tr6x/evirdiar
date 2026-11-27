namespace Evirdiar.FileSystem;

[Flags]
public enum FileRights
{
    None = 0,
    Read = 1,
    Write = 2,
    Delete = 4
}

public sealed record OpenFile(Guid Handle, string Path, int ProcessId, FileRights Access, FileRights Share);

/// <summary>Tracks open handles and Windows share compatibility within one mounted volume.</summary>
public sealed class OpenFiles
{
    private const FileRights All = FileRights.Read | FileRights.Write | FileRights.Delete;
    private readonly object gate = new();
    private readonly Dictionary<Guid, (string Identity, OpenFile File)> byHandle = new();
    private readonly Dictionary<string, List<OpenFile>> byIdentity = new(StringComparer.Ordinal);

    // The filesystem adapter must supply the same identity for aliases of the same object.
    public bool TryOpen(string identity, string path, int processId, FileRights access, FileRights share,
        out OpenFile? file)
    {
        ArgumentException.ThrowIfNullOrEmpty(identity);
        ArgumentException.ThrowIfNullOrEmpty(path);
        if ((access & ~All) != 0) throw new ArgumentOutOfRangeException(nameof(access));
        if ((share & ~All) != 0) throw new ArgumentOutOfRangeException(nameof(share));

        lock (gate)
        {
            if (!byIdentity.TryGetValue(identity, out var existing))
                byIdentity.Add(identity, existing = []);
            foreach (var other in existing)
            {
                if ((access & ~other.Share) != 0 || (other.Access & ~share) != 0)
                {
                    file = null;
                    return false;
                }
            }

            file = new OpenFile(Guid.NewGuid(), path, processId, access, share);
            existing.Add(file);
            byHandle.Add(file.Handle, (identity, file));
            return true;
        }
    }

    public bool Close(Guid handle)
    {
        lock (gate)
        {
            if (!byHandle.Remove(handle, out var entry)) return false;
            var existing = byIdentity[entry.Identity];
            existing.Remove(entry.File);
            if (existing.Count == 0) byIdentity.Remove(entry.Identity);
            return true;
        }
    }

    public IReadOnlyList<OpenFile> Snapshot()
    {
        lock (gate) return byHandle.Values.Select(entry => entry.File).ToArray();
    }
}
