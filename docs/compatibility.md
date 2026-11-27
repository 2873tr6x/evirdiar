# RaiDrive compatibility research

The reference build is RaiDrive 2023.9.256. REA inspected the installed PE/CLI artifacts and the installer certificate table without executing them.

| Artifact | SHA-256 | Observation |
| --- | --- | --- |
| `RaiDrive.dll` | `e3e1defb45e2e47ec36de98d576dd669e6e4d2703faa674223c2baa70dd7d38d` | x64 CIL assembly targeting .NET 6 |
| `RaiDrive.Service.x64.dll` | `b1ce67ee51ccadc561bfe5ed93ecb0d8f3cb9c8b13de25e764e5bfc3847e2f20` | x64 PE/CLI assembly with IL-only flag clear, targeting .NET 6 |
| `RaiDrive_2023.9.256_x64.exe` | `286da4eb70e87ca4bfe6183ea077185990b408e406192d2faca4dd6540d24698` | x86 PE32 installer bootstrapper with a PKCS#7 certificate entry |

Both assemblies returned partial metadata and no reliable MVID. The static pass establishes binary identity and runtime metadata. Mount semantics, cache policies, retry timing, service privileges, and signature trust remain unverified.

evirdiar uses .NET for its desktop and process-management code. rclone supplies the storage backends and VFS. WinFsp exposes the resulting filesystem to Windows. This separates UI releases from filesystem driver and provider upgrades. See the [rclone mount documentation](https://rclone.org/commands/rclone_mount/) for the available VFS options.

Use documented behavior and repeatable measurements to prioritize compatibility work. For caching, exercise directory browsing, sequential reads, random seeks, and upload recovery using the same dataset and provider. Record time to first byte, transfer throughput, API request counts, disk use, and recovery after a network interruption. Use a disposable account for remote tests.
