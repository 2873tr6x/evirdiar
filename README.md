# evirdiar

An open-source Windows desktop app for mounting rclone remotes as drive letters. Early development preview for Windows x64.

## Using the app

1. Open **Configure storage** and follow rclone's interactive configuration. OAuth providers can open your default browser.
2. When the console closes, choose your remote and an available drive letter. Optionally set an HTTP or SOCKS5 proxy for rclone mount traffic.
3. Save the profile and select **Mount**. Open the drive in Explorer after its status changes to **Mounted**.

Profiles, rclone credentials, caches, and mount logs live in your Windows user profile under `%LOCALAPPDATA%\evirdiar`. The rclone setup console uses the user's existing proxy environment. Browser authorization uses the browser's settings. Mounts run in the signed-in user's session. Closing the window keeps evirdiar running in the Windows notification area. Finish file operations before disconnecting a drive or choosing **Exit** from the tray menu.

## Building and contributing

The Avalonia desktop UI is in `src/evirdiar`. Its rclone process adapter owns command arguments and mount supervision. Use the .NET 10 SDK and Inno Setup 6 to build locally.

```powershell
dotnet build src/evirdiar
./installer/package.ps1
```

The packaging script downloads the pinned rclone and WinFsp artifacts and verifies SHA-256 before use. Releases generated from version tags include an x64 installer and SHA-256 manifest. The installer preinstalls WinFsp when required and places rclone under the evirdiar installation directory.

For changes to mounts, describe how you verified drive visibility, read/write behavior, reconnects, and cleanup on Windows. For provider-specific changes, use test accounts and keep credentials out of issues and pull requests.

## Roadmap

- Installed Windows service, graceful unmount, and supervisor crash recovery.
- SOCKS4 and authenticated proxies, followed by optional per-drive Xray routing.
- Release discovery, authenticated updates, and coordinated WinFsp/rclone upgrades.
- Translate setup and diagnostic messages, then expand to additional locales. The desktop labels follow Windows UI language for English, Simplified Chinese, Traditional Chinese, Korean, and Japanese.
- Provider icons, interactive onboarding, and cache tuning backed by reproducible benchmarks.
- Feature research based on [RaiDrive documentation](https://docs.raidrive.com/), including network-drive mode, access options, and troubleshooting.

evirdiar uses its own interface and branding. See [compatibility research](docs/compatibility.md) for findings and [third-party notices](THIRD-PARTY.md) for dependency terms.
