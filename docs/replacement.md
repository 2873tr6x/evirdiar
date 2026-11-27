# RaiDrive replacement engineering

## Reference installation

The local reference is RaiDrive 2023.9.256. Current documentation describes a newer rolling reference. Treat its options as product requirements and verify the older binary separately.

| Component | Evidence | Finding |
| --- | --- | --- |
| Desktop | PE assembly references | WPF, MahApps.Metro, WebView2, pipes, S3 SDK, Rebex networking, and Windows protected-data APIs are referenced. A reference establishes a dependency or code path worth investigating. |
| Service | SCM registry and running processes | An automatic delayed-start LocalSystem service runs in Session 0 alongside a desktop process in Session 1. The queried SCM failure actions contained no restart actions. |
| Filesystem | Driver CAB inventory and SCM registry | The CAB contains the CBFS 6 driver and notification and network redirector components. The installed cbfs6 driver is registered separately. |
| Service adapter | ILSpy type reconstruction | A CBFS-backed class implements a filesystem interface and accepts a remote-drive interface at initialization. The reconstructed declarations expose open-file enumeration, timeout reset, mount/reset/unmount, global and read-only state, and offset-based buffer callbacks. |
| Shell integration | Installed binary inventory | Separate shell extension and thumbnail handler DLLs ship with the desktop and service executables. Their active registrations and runtime behaviors still need verification. |

The REA managed metadata pass is recorded in [compatibility research](compatibility.md). The REA transport was unavailable for the follow-up. The managed-reference inspection used .NET PEReader, and the focused adapter reconstruction used the locally supplied ILSpy library without loading the target assembly. Obfuscated or unresolved method bodies limit the result. Decompiled source and proprietary binaries are kept out of version control.

The desktop contains named-pipe client and server types. Endpoints, message direction, message framing, and authentication between components require runtime corroboration. Driver callbacks do not establish durable write behavior, cross-host locking, cache policy, or the behavior of each provider.

## Replacement boundaries

- The desktop manages configuration, provider login, tray workflows, and operation visibility.
- The service owns mount lifecycle, restart policy, session and user ownership, and the control API. Use a versioned evirdiar protocol and authorize requests by Windows identity.
- A WinFsp adapter translates Windows filesystem operations into evirdiar operations. evirdiar owns open-file bookkeeping, per-request context, namespace behavior, and cache/writeback policy. Use a provider interface so direct implementations and rclone-backed providers can share the same filesystem semantics.
- Treat provider tokens as credentials for the account that authorized them. Separate private session mounts from explicitly configured public, boot-time mounts.

## Acceptance scenarios

| Surface | Test |
| --- | --- |
| Desktop and tray | Add, edit, reconnect, disconnect, and remove a test drive. Close the window and check the tray, mount visibility, and active operations. |
| Service | Compare a private sign-in mount and a public boot mount with two Windows users. Kill the desktop and then, in a disposable VM, the mount worker. Check that leases, status, and persisted profiles recover correctly. |
| Mount visibility | Verify network vs. local disk presentation, volume label, folder mount, elevated/non-elevated Explorer visibility, removal, and occupied mount-point errors. |
| File semantics | Exercise FILE_SHARE_READ/WRITE/DELETE combinations, rename with open handles, case-only rename, offset reads and writes, truncate, flush, and disconnect with open handles. Record the Win32 status and remote requests. |
| Cache | Compare cold and warm directory listing, sequential reads, random seeks, and mutations made by another client. Record bytes, requests and visibility delay. |
| Writeback | Inject a connection loss before and after a flush. Restart in a disposable VM and compare file contents, duplicate uploads, and reported failures. |
| Provider setup | Test WebDAV on a controlled server first. Add SFTP, S3-compatible storage and OAuth-backed providers with disposable accounts. Measure provider-specific limits separately. |
| Proxy | Compare the same test provider through direct, HTTP, SOCKS4/SOCKS4a, and SOCKS5 routes. Include DNS placement, authentication, per-drive isolation and no silent direct fallback. |
| Shell and settings | Compare process monitoring, thumbnails, file locking, import/export, cache settings, per-drive options, localization and updates. |

See the current [general options](https://docs.raidrive.com/gui/options/general/) and [RaiDrive documentation](https://docs.raidrive.com/). The first code in the replacement filesystem layer is the open-handle registry. Mount integration and the acceptance scenarios remain open.
